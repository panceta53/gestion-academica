using FluentValidation;

namespace Academic.Application.Common.Paging;

/// <summary>
/// What every list of CONTRATOS.yaml can be asked: a page, a text to search and an order.
/// </summary>
public abstract record ListQuery(PageRequest Paging, string? Search, string? SortBy, string? Direction)
{
    public const string Ascending = "asc";
    public const string Descending = "desc";

    /// <summary>Longest search text the API accepts.</summary>
    public const int MaxSearchLength = 100;
}

internal abstract class ListQueryValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : ListQuery
{
    protected ListQueryValidator(params string[] sortableFields)
    {
        // The fields are reported with the names of the API's query parameters.
        RuleFor(query => query.Paging).SetValidator(new PageRequestValidator()).OverridePropertyName(string.Empty);

        RuleFor(query => query.Search).Cascade(CascadeMode.Stop)
            .MaximumLength(ListQuery.MaxSearchLength).WithMessage("La búsqueda no puede superar 100 caracteres.")
            .Must(search => search is null || !search.Any(char.IsControl)).WithMessage("La búsqueda no es válida.")
            .OverridePropertyName("busqueda");

        RuleFor(query => query.SortBy)
            .Must(field => field is null || sortableFields.Contains(field))
            .WithMessage($"Solo se puede ordenar por {Options(sortableFields)}.")
            .OverridePropertyName("ordenarPor");

        RuleFor(query => query.Direction)
            .Must(direction => direction is null or ListQuery.Ascending or ListQuery.Descending)
            .WithMessage("La dirección debe ser asc o desc.")
            .OverridePropertyName("direccion");
    }

    // "a, b o c".
    private static string Options(string[] fields) =>
        fields.Length < 2 ? string.Concat(fields) : $"{string.Join(", ", fields[..^1])} o {fields[^1]}";
}
