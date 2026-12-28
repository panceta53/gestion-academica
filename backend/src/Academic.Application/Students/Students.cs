using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Common.Results;
using Academic.Domain.Students;
using FluentValidation;

namespace Academic.Application.Students;

public sealed record ListStudentsQuery(PageRequest Paging, string? Search, string? SortBy, string? Direction)
    : ListPeopleQuery(Paging, Search, SortBy, Direction);

public sealed record GetStudentQuery(int Id);

public sealed record CreateStudentCommand(string? Name);

public sealed record UpdateStudentCommand(int Id, string? Name);

/// <summary>Answers the id of the deleted student.</summary>
public sealed record DeleteStudentCommand(int Id);

internal sealed class ListStudentsQueryValidator : ListPeopleQueryValidator<ListStudentsQuery>;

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

public sealed class ListStudentsHandler(IStudentStore students)
    : IQueryHandler<ListStudentsQuery, PagedResult<Person>>
{
    public async Task<Result<PagedResult<Person>>> HandleAsync(
        ListStudentsQuery query, CancellationToken cancellationToken = default) =>
        await students.ListAsync(query, cancellationToken);
}

public sealed class GetStudentHandler(IStudentStore students) : IQueryHandler<GetStudentQuery, Person>
{
    public Task<Result<Person>> HandleAsync(GetStudentQuery query, CancellationToken cancellationToken = default) =>
        PersonUseCases.FindAsync(students, query.Id, cancellationToken);
}

public sealed class CreateStudentHandler(IStudentStore students) : ICommandHandler<CreateStudentCommand, Person>
{
    public Task<Result<Person>> HandleAsync(
        CreateStudentCommand command, CancellationToken cancellationToken = default) =>
        PersonUseCases.CreateAsync(students, new Student(command.Name!), cancellationToken);
}

public sealed class UpdateStudentHandler(IStudentStore students) : ICommandHandler<UpdateStudentCommand, Person>
{
    public Task<Result<Person>> HandleAsync(
        UpdateStudentCommand command, CancellationToken cancellationToken = default) =>
        PersonUseCases.RenameAsync(students, command.Id, command.Name!, cancellationToken);
}

public sealed class DeleteStudentHandler(IStudentStore students) : ICommandHandler<DeleteStudentCommand, int>
{
    public Task<Result<int>> HandleAsync(
        DeleteStudentCommand command, CancellationToken cancellationToken = default) =>
        PersonUseCases.DeleteAsync(students, command.Id, "el estudiante", cancellationToken);
}
