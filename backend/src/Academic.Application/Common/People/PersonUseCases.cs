using Academic.Application.Common.Results;
using Academic.Domain.Common;

namespace Academic.Application.Common.People;

/// <summary>
/// What the use cases of students and teachers do alike.
/// </summary>
internal static class PersonUseCases
{
    private static ResultError Missing { get; } = ResultError.NotFound("El registro ya no existe.");

    public static async Task<Result<Person>> FindAsync<TPerson>(
        IPersonStore<TPerson> store, int id, CancellationToken cancellationToken)
        where TPerson : RegisteredPerson =>
        await store.FindAsync(id, cancellationToken) is { } person ? person : Missing;

    public static async Task<Result<Person>> CreateAsync<TPerson>(
        IPersonStore<TPerson> store, TPerson person, CancellationToken cancellationToken)
        where TPerson : RegisteredPerson
    {
        var id = await store.AddAsync(person, cancellationToken);

        return new Person(id, person.Name);
    }

    public static async Task<Result<Person>> RenameAsync<TPerson>(
        IPersonStore<TPerson> store, int id, string name, CancellationToken cancellationToken)
        where TPerson : RegisteredPerson
    {
        var kept = PersonName.From(name);

        return await store.RenameAsync(id, kept, cancellationToken) ? new Person(id, kept) : Missing;
    }

    /// <summary>
    /// Deletes a person that nothing points to. Grades are reported before any other reason (RN-05).
    /// </summary>
    /// <param name="noun">How the messages name the person, such as "el profesor".</param>
    /// <param name="otherReason">Answers why else the person has to stay, if anything.</param>
    public static async Task<Result<int>> DeleteAsync<TPerson>(
        IPersonStore<TPerson> store,
        int id,
        string noun,
        CancellationToken cancellationToken,
        Func<Task<ResultError?>>? otherReason = null)
        where TPerson : RegisteredPerson
    {
        async Task<ResultError?> ReasonToStayAsync()
        {
            var grades = await store.CountGradesAsync(id, cancellationToken);
            if (grades > 0)
            {
                return ResultError.Conflict(
                    $"No se puede eliminar: {noun} tiene {grades} {(grades == 1 ? "nota registrada" : "notas registradas")}.");
            }

            return otherReason is null ? null : await otherReason();
        }

        if (await ReasonToStayAsync() is { } reason)
        {
            return reason;
        }

        return await store.DeleteAsync(id, cancellationToken) switch
        {
            DeleteOutcome.Deleted => id,
            DeleteOutcome.NotFound => Missing,
            // Something was linked after the checks, and the foreign key stopped the deletion.
            _ => await ReasonToStayAsync()
                ?? ResultError.Conflict($"No se puede eliminar: {noun} está en uso."),
        };
    }
}
