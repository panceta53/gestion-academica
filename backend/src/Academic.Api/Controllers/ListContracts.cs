using System.Text.Json.Serialization;
using Academic.Application.Common.Paging;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Api.Controllers;

// The names on the wire are the ones of docs/CONTRATOS.yaml.

/// <summary>The query parameters every list accepts.</summary>
public sealed class ListParameters
{
    [FromQuery(Name = "pagina")]
    public int Page { get; init; } = 1;

    [FromQuery(Name = "tamanioPagina")]
    public int PageSize { get; init; } = PageRequest.DefaultPageSize;

    [FromQuery(Name = "busqueda")]
    public string? Search { get; init; }

    [FromQuery(Name = "ordenarPor")]
    public string? SortBy { get; init; }

    [FromQuery(Name = "direccion")]
    public string? Direction { get; init; }
}

public sealed record PageResponse<T>(
    [property: JsonPropertyName("items")] IReadOnlyList<T> Items,
    [property: JsonPropertyName("paginaActual")] int Page,
    [property: JsonPropertyName("tamanioPagina")] int PageSize,
    [property: JsonPropertyName("totalRegistros")] int TotalItems,
    [property: JsonPropertyName("totalPaginas")] int TotalPages);

internal static class PageResponse
{
    public static PageResponse<TResponse> From<T, TResponse>(PagedResult<T> page, Func<T, TResponse> map) =>
        new([.. page.Items.Select(map)], page.Page, page.PageSize, page.TotalItems, page.TotalPages);
}
