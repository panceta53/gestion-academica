using FluentValidation;

namespace Academic.Application.Common.Paging;

public sealed class PageRequestValidator : AbstractValidator<PageRequest>
{
    public PageRequestValidator()
    {
        // The fields are reported with the names of the API's query parameters.
        RuleFor(request => request.Page)
            .GreaterThanOrEqualTo(1)
            .OverridePropertyName("pagina")
            .WithMessage("La página debe ser mayor o igual a 1.");

        RuleFor(request => request.PageSize)
            .Must(size => PageRequest.AllowedPageSizes.Contains(size))
            .OverridePropertyName("tamanioPagina")
            .WithMessage("El tamaño de página debe ser 10, 25 o 50.");
    }
}
