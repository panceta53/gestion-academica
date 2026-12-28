using Academic.Application.Students;
using Academic.Application.Teachers;
using Academic.Domain.Grades;
using FluentValidation;

namespace Academic.Application.Grades;

/// <summary>
/// The fields of a grade about to be saved, with the teacher already decided by the role. They are
/// checked after the ownership, so a grade of someone else is refused whatever it carries.
/// </summary>
public sealed record GradeDraft(string? Name, int? StudentId, int? TeacherId, decimal? Value)
{
    internal const string StudentMessage = "Seleccione un estudiante.";
    internal const string TeacherMessage = "Seleccione un profesor.";
    public const string ValueMessage = "El valor debe estar entre 0.00 y 5.00.";

    // Only for a draft that passed the validation.
    internal Grade ToGrade() => new(Name!, TeacherId!.Value, StudentId!.Value, Value!.Value);
}

internal sealed class GradeDraftValidator : AbstractValidator<GradeDraft>
{
    public GradeDraftValidator(IStudentStore students, ITeacherStore teachers)
    {
        RuleFor(draft => draft.Name).Cascade(CascadeMode.Stop)
            .Must(Grade.HasValidName).WithMessage("El nombre debe tener entre 3 y 100 caracteres.")
            // The database rejects some control characters, such as NUL, with an error of its own.
            .Must(name => !name!.Trim().Any(char.IsControl)).WithMessage("El nombre no es válido.")
            .OverridePropertyName("nombre");

        RuleFor(draft => draft.StudentId)
            .MustAsync(async (id, cancellationToken) =>
                id is { } student && await students.FindAsync(student, cancellationToken) is not null)
            .WithMessage(GradeDraft.StudentMessage)
            .OverridePropertyName("idEstudiante");

        RuleFor(draft => draft.TeacherId)
            .MustAsync(async (id, cancellationToken) =>
                id is { } teacher && await teachers.FindAsync(teacher, cancellationToken) is not null)
            .WithMessage(GradeDraft.TeacherMessage)
            .OverridePropertyName("idProfesor");

        RuleFor(draft => draft.Value)
            .Must(value => value is { } number && Grade.HasValidValue(number))
            .WithMessage(GradeDraft.ValueMessage)
            .OverridePropertyName("valor");
    }
}
