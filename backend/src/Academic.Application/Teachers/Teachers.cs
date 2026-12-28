using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Common.Results;
using Academic.Domain.Teachers;
using FluentValidation;

namespace Academic.Application.Teachers;

public sealed record ListTeachersQuery(
    PageRequest Paging, string? Search, string? SortBy, string? Direction, bool WithoutUser = false)
    : ListPeopleQuery(Paging, Search, SortBy, Direction);

public sealed record GetTeacherQuery(int Id);

public sealed record CreateTeacherCommand(string? Name);

public sealed record UpdateTeacherCommand(int Id, string? Name);

/// <summary>Answers the id of the deleted teacher.</summary>
public sealed record DeleteTeacherCommand(int Id);

internal sealed class ListTeachersQueryValidator : ListPeopleQueryValidator<ListTeachersQuery>;

internal sealed class CreateTeacherCommandValidator : AbstractValidator<CreateTeacherCommand>
{
    public CreateTeacherCommandValidator() =>
        RuleFor(command => command.Name).IsPersonName().OverridePropertyName("nombre");
}

internal sealed class UpdateTeacherCommandValidator : AbstractValidator<UpdateTeacherCommand>
{
    public UpdateTeacherCommandValidator() =>
        RuleFor(command => command.Name).IsPersonName().OverridePropertyName("nombre");
}

public sealed class ListTeachersHandler(ITeacherStore teachers)
    : IQueryHandler<ListTeachersQuery, PagedResult<Person>>
{
    public async Task<Result<PagedResult<Person>>> HandleAsync(
        ListTeachersQuery query, CancellationToken cancellationToken = default) =>
        await teachers.ListAsync(query, cancellationToken);
}

public sealed class GetTeacherHandler(ITeacherStore teachers) : IQueryHandler<GetTeacherQuery, Person>
{
    public Task<Result<Person>> HandleAsync(GetTeacherQuery query, CancellationToken cancellationToken = default) =>
        PersonUseCases.FindAsync(teachers, query.Id, cancellationToken);
}

public sealed class CreateTeacherHandler(ITeacherStore teachers) : ICommandHandler<CreateTeacherCommand, Person>
{
    public Task<Result<Person>> HandleAsync(
        CreateTeacherCommand command, CancellationToken cancellationToken = default) =>
        PersonUseCases.CreateAsync(teachers, new Teacher(command.Name!), cancellationToken);
}

public sealed class UpdateTeacherHandler(ITeacherStore teachers) : ICommandHandler<UpdateTeacherCommand, Person>
{
    public Task<Result<Person>> HandleAsync(
        UpdateTeacherCommand command, CancellationToken cancellationToken = default) =>
        PersonUseCases.RenameAsync(teachers, command.Id, command.Name!, cancellationToken);
}

public sealed class DeleteTeacherHandler(ITeacherStore teachers) : ICommandHandler<DeleteTeacherCommand, int>
{
    public Task<Result<int>> HandleAsync(
        DeleteTeacherCommand command, CancellationToken cancellationToken = default) =>
        PersonUseCases.DeleteAsync(teachers, command.Id, "el profesor", cancellationToken, async () =>
            // RN-18
            await teachers.HasUserAsync(command.Id, cancellationToken)
                ? ResultError.Conflict("No se puede eliminar: el profesor está vinculado a un usuario.")
                : null);
}
