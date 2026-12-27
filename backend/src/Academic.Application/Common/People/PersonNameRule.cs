using Academic.Domain.Common;
using FluentValidation;

namespace Academic.Application.Common.People;

internal static class PersonNameRule
{
    public static IRuleBuilderOptions<T, string?> IsPersonName<T>(this IRuleBuilderInitial<T, string?> rule) => rule
        .Cascade(CascadeMode.Stop)
        .Must(PersonName.HasValidLength).WithMessage("El nombre debe tener entre 3 y 100 caracteres.")
        // The database rejects some control characters, such as NUL, with an error of its own.
        .Must(name => !name!.Trim().Any(char.IsControl)).WithMessage("El nombre no es válido.");
}
