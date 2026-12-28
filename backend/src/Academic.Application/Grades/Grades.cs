using Academic.Application.Auth;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.Results;
using Academic.Domain.Grades;
using FluentValidation;

namespace Academic.Application.Grades;

public sealed record ListGradesQuery(
    PageRequest Paging, string? Search, string? SortBy, string? Direction, int? StudentId, int? TeacherId,
    decimal? MinimumValue, decimal? MaximumValue)
    : ListQuery(Paging, Search, SortBy, Direction)
{
    public const string SortById = "id";
    public const string SortByName = "nombre";
    public const string SortByStudent = "estudiante";
    public const string SortByTeacher = "profesor";
    public const string SortByValue = "valor";
}

public sealed record GetGradeQuery(int Id);

public sealed record CreateGradeCommand(string? Name, int? StudentId, int? TeacherId, decimal? Value);

public sealed record UpdateGradeCommand(int Id, string? Name, int? StudentId, int? TeacherId, decimal? Value);

/// <summary>Answers the id of the deleted grade.</summary>
public sealed record DeleteGradeCommand(int Id);

internal sealed class ListGradesQueryValidator : ListQueryValidator<ListGradesQuery>
{
    public ListGradesQueryValidator()
        : base(
            ListGradesQuery.SortByStudent,
            ListGradesQuery.SortByTeacher,
            ListGradesQuery.SortByValue,
            ListGradesQuery.SortByName,
            ListGradesQuery.SortById)
    {
        RuleFor(query => query.MinimumValue).Cascade(CascadeMode.Stop)
            .Must(IsGradeValue).WithMessage(GradeDraft.ValueMessage)
            .Must((query, minimum) => !(minimum > query.MaximumValue && IsGradeValue(query.MaximumValue)))
            .WithMessage("El valor mínimo no puede ser mayor que el máximo.")
            .OverridePropertyName("valorMin");

        RuleFor(query => query.MaximumValue)
            .Must(IsGradeValue).WithMessage(GradeDraft.ValueMessage)
            .OverridePropertyName("valorMax");
    }

    private static bool IsGradeValue(decimal? value) => value is not { } bound || Grade.HasValidValue(bound);
}

public sealed class ListGradesHandler(IGradeStore grades, ICurrentUser user)
    : IQueryHandler<ListGradesQuery, PagedResult<GradeDetails>>
{
    public async Task<Result<PagedResult<GradeDetails>>> HandleAsync(
        ListGradesQuery query, CancellationToken cancellationToken = default)
    {
        if (query.TeacherId is { } asked && !user.MayUseTeacher(asked))
        {
            return GradeAccess.Forbidden;
        }

        return await grades.ListAsync(
            query with { TeacherId = user.OwnerScope() ?? query.TeacherId }, cancellationToken);
    }
}

public sealed class GetGradeHandler(IGradeStore grades, ICurrentUser user)
    : IQueryHandler<GetGradeQuery, GradeDetails>
{
    public async Task<Result<GradeDetails>> HandleAsync(
        GetGradeQuery query, CancellationToken cancellationToken = default)
    {
        if (await grades.FindAsync(query.Id, cancellationToken) is not { } grade)
        {
            return GradeAccess.Missing;
        }

        return user.MayUseTeacher(grade.TeacherId) ? grade : GradeAccess.Forbidden;
    }
}

public sealed class CreateGradeHandler(IGradeStore grades, ICurrentUser user, IEnumerable<IValidator<GradeDraft>> validators)
    : ICommandHandler<CreateGradeCommand, GradeDetails>
{
    public async Task<Result<GradeDetails>> HandleAsync(
        CreateGradeCommand command, CancellationToken cancellationToken = default)
    {
        if (user.OwnsNothing() || (command.TeacherId is { } sent && !user.MayUseTeacher(sent)))
        {
            return GradeAccess.Forbidden;
        }

        var draft = new GradeDraft(
            command.Name, command.StudentId, user.OwnerScope() ?? command.TeacherId, command.Value);
        if (await RequestValidation.CheckAsync(draft, validators, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var grade = draft.ToGrade();
        var (outcome, id) = await grades.AddAsync(grade, cancellationToken);

        return outcome == GradeWrite.Saved
            ? await GradeWrites.ReadBackAsync(grades, id, cancellationToken)
            : GradeWrites.Failure(outcome, grade.Name);
    }
}

public sealed class UpdateGradeHandler(IGradeStore grades, ICurrentUser user, IEnumerable<IValidator<GradeDraft>> validators)
    : ICommandHandler<UpdateGradeCommand, GradeDetails>
{
    public async Task<Result<GradeDetails>> HandleAsync(
        UpdateGradeCommand command, CancellationToken cancellationToken = default)
    {
        if (await grades.FindAsync(command.Id, cancellationToken) is not { } stored)
        {
            return GradeAccess.Missing;
        }

        // Neither the grade of another teacher, nor handing one's own to another.
        if (!user.MayUseTeacher(stored.TeacherId)
            || (command.TeacherId is { } sent && !user.MayUseTeacher(sent)))
        {
            return GradeAccess.Forbidden;
        }

        var draft = new GradeDraft(
            command.Name, command.StudentId, user.OwnerScope() ?? command.TeacherId, command.Value);
        if (await RequestValidation.CheckAsync(draft, validators, cancellationToken) is { } invalid)
        {
            return invalid;
        }

        var grade = draft.ToGrade();
        var outcome = await grades.UpdateAsync(command.Id, grade, user.OwnerScope(), cancellationToken);

        return outcome switch
        {
            GradeWrite.Saved => await GradeWrites.ReadBackAsync(grades, command.Id, cancellationToken),
            GradeWrite.NotFound => await GradeWrites.LostAsync(grades, command.Id, cancellationToken),
            _ => GradeWrites.Failure(outcome, grade.Name),
        };
    }
}

public sealed class DeleteGradeHandler(IGradeStore grades, ICurrentUser user)
    : ICommandHandler<DeleteGradeCommand, int>
{
    public async Task<Result<int>> HandleAsync(
        DeleteGradeCommand command, CancellationToken cancellationToken = default)
    {
        if (await grades.FindAsync(command.Id, cancellationToken) is not { } stored)
        {
            return GradeAccess.Missing;
        }

        if (!user.MayUseTeacher(stored.TeacherId))
        {
            return GradeAccess.Forbidden;
        }

        return await grades.DeleteAsync(command.Id, user.OwnerScope(), cancellationToken)
            ? command.Id
            : await GradeWrites.LostAsync(grades, command.Id, cancellationToken);
    }
}

internal static class GradeWrites
{
    public static async Task<Result<GradeDetails>> ReadBackAsync(
        IGradeStore grades, int id, CancellationToken cancellationToken) =>
        await grades.FindAsync(id, cancellationToken) is { } grade ? grade : GradeAccess.Missing;

    /// <summary>Why a write found nothing: the grade is gone, or it changed hands meanwhile.</summary>
    public static async Task<ResultError> LostAsync(
        IGradeStore grades, int id, CancellationToken cancellationToken) =>
        await grades.FindAsync(id, cancellationToken) is null ? GradeAccess.Missing : GradeAccess.Forbidden;

    public static ResultError Failure(GradeWrite outcome, string name) => outcome switch
    {
        GradeWrite.Duplicate => ResultError.Conflict(
            $"Ya existe la nota \"{name}\" para este estudiante y profesor."),
        GradeWrite.StudentMissing => Field("idEstudiante", GradeDraft.StudentMessage),
        GradeWrite.TeacherMissing => Field("idProfesor", GradeDraft.TeacherMessage),
        _ => throw new InvalidOperationException($"Unexpected outcome: {outcome}."),
    };

    private static ResultError Field(string name, string message) =>
        ResultError.Validation(new Dictionary<string, string[]> { [name] = [message] });
}
