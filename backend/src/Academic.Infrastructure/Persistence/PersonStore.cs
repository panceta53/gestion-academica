using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academic.Infrastructure.Persistence;

internal abstract class PersonStore<TPerson>(AcademicDbContext context) : IPersonStore<TPerson>
    where TPerson : RegisteredPerson
{
    protected AcademicDbContext Context { get; } = context;

    public Task<Person?> FindAsync(int id, CancellationToken cancellationToken) =>
        Context.Set<TPerson>().AsNoTracking()
            .Where(person => person.Id == id)
            .Select(person => new Person(person.Id, person.Name))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<int> AddAsync(TPerson person, CancellationToken cancellationToken)
    {
        Context.Set<TPerson>().Add(person);
        await Context.SaveChangesAsync(cancellationToken);

        return person.Id;
    }

    // One statement, so a person deleted meanwhile is simply not found. The last edit wins.
    public async Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken) =>
        await Context.Set<TPerson>().Where(person => person.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(person => person.Name, name), cancellationToken) > 0;

    public abstract Task<int> CountGradesAsync(int id, CancellationToken cancellationToken);

    public async Task<DeleteOutcome> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await Context.Set<TPerson>().Where(person => person.Id == id)
                .ExecuteDeleteAsync(cancellationToken);

            return deleted > 0 ? DeleteOutcome.Deleted : DeleteOutcome.NotFound;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return DeleteOutcome.InUse;
        }
    }

    /// <summary>Searches, orders and pages the people given.</summary>
    protected static Task<PagedResult<Person>> ListPeopleAsync(
        IQueryable<TPerson> people, ListPeopleQuery query, CancellationToken cancellationToken)
    {
        if (query.Search?.Trim() is { Length: > 0 } search)
        {
            var pattern = LikePattern.Containing(search);
            people = people.Where(person => EF.Functions.ILike(person.Name, pattern, LikePattern.Escape));
        }

        var descending = query.Direction == ListQuery.Descending;
        var ordered = (query.SortBy, descending) switch
        {
            (ListPeopleQuery.SortById, false) => people.OrderBy(person => person.Id),
            (ListPeopleQuery.SortById, true) => people.OrderByDescending(person => person.Id),
            (_, false) => people.OrderBy(person => EF.Functions.Collate(person.Name, Collations.Spanish)).ThenBy(person => person.Id),
            (_, true) => people
                .OrderByDescending(person => EF.Functions.Collate(person.Name, Collations.Spanish)).ThenBy(person => person.Id),
        };

        return ordered.ToPagedResultAsync(
            query.Paging, person => new Person(person.Id, person.Name), cancellationToken);
    }
}
