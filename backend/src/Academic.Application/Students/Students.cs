using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Common.Results;
using Academic.Domain.Common;
using Academic.Domain.Students;
using FluentValidation;

namespace Academic.Application.Students;

public sealed record ListStudentsQuery(PageRequest Paging, string? Search, string? SortBy, string? Direction)
    : ListQuery(Paging, Search, SortBy, Direction)
{
    public const string SortByName = "nombre";
    public const string SortById = "id";
}

public sealed record GetStudentQuery(int Id);

public sealed record CreateStudentCommand(string? Name);

public sealed record UpdateStudentCommand(int Id, string? Name);

/// <summary>Answers the id of the deleted student.</summary>
public sealed record DeleteStudentCommand(int Id);

internal sealed class ListStudentsQueryValidator()
    : ListQueryValidator<ListStudentsQuery>(ListStudentsQuery.SortByName, ListStudentsQuery.SortById);

internal sealed class CreateStudentCommandValidator : AbstractValidator<CreateStudentCommand>
{
    public CreateStudentCommandValidator() =>
        RuleFor(command => command.Name).IsPersonName().OverridePropertyName("nombre");
}

internal sealed class UpdateStudentCommandValidator : AbstractValidator<UpdateStudentCommand>
{
    public UpdateStudentCommandValidator() =>
        RuleFor(command => command.Name).IsPersonName().OverridePropertyName("nombre");
}

internal static class StudentErrors
{
    public static ResultError Missing { get; } = ResultError.NotFound("El registro ya no existe.");

    public static ResultError HasGrades(int grades) => ResultError.Conflict(
        $"No se puede eliminar: el estudiante tiene {grades} {(grades == 1 ? "nota registrada" : "notas registradas")}.");
}

public sealed class ListStudentsHandler(IStudentStore students)
    : IQueryHandler<ListStudentsQuery, PagedResult<Person>>
{
    public async Task<Result<PagedResult<Person>>> HandleAsync(
        ListStudentsQuery query, CancellationToken cancellationToken = default) =>
        await students.ListAsync(query, cancellationToken);
}

public sealed class GetStudentHandler(IStudentStore students) : IQueryHandler<GetStudentQuery, Person>
{
    public async Task<Result<Person>> HandleAsync(GetStudentQuery query, CancellationToken cancellationToken = default) =>
        await students.FindAsync(query.Id, cancellationToken) is { } student ? student : StudentErrors.Missing;
}

public sealed class CreateStudentHandler(IStudentStore students) : ICommandHandler<CreateStudentCommand, Person>
{
    public async Task<Result<Person>> HandleAsync(
        CreateStudentCommand command, CancellationToken cancellationToken = default)
    {
        var student = new Student(command.Name!);
        var id = await students.AddAsync(student, cancellationToken);

        return new Person(id, student.Name);
    }
}

public sealed class UpdateStudentHandler(IStudentStore students) : ICommandHandler<UpdateStudentCommand, Person>
{
    public async Task<Result<Person>> HandleAsync(
        UpdateStudentCommand command, CancellationToken cancellationToken = default)
    {
        var name = PersonName.From(command.Name!);

        return await students.RenameAsync(command.Id, name, cancellationToken)
            ? new Person(command.Id, name)
            : StudentErrors.Missing;
    }
}

public sealed class DeleteStudentHandler(IStudentStore students) : ICommandHandler<DeleteStudentCommand, int>
{
    public async Task<Result<int>> HandleAsync(
        DeleteStudentCommand command, CancellationToken cancellationToken = default)
    {
        // RN-05
        var grades = await students.CountGradesAsync(command.Id, cancellationToken);
        if (grades > 0)
        {
            return StudentErrors.HasGrades(grades);
        }

        return await students.DeleteAsync(command.Id, cancellationToken) switch
        {
            DeleteOutcome.Deleted => command.Id,
            DeleteOutcome.NotFound => StudentErrors.Missing,
            // A grade was created after the count, and the foreign key stopped the deletion.
            _ => StudentErrors.HasGrades(await students.CountGradesAsync(command.Id, cancellationToken)),
        };
    }
}
