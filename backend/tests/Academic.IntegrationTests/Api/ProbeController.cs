using System.Diagnostics.CodeAnalysis;
using Academic.Api.Errors;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Academic.IntegrationTests.Api;

/// <summary>
/// Stands in for a real resource, so the use case pipeline can be exercised over HTTP.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("test/probe")]
public sealed class ProbeController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromServices] IQueryHandler<PageRequest, int> handler,
        [FromQuery(Name = "pagina")] int page = 1,
        [FromQuery(Name = "tamanioPagina")] int pageSize = PageRequest.DefaultPageSize) =>
        (await handler.HandleAsync(new PageRequest(page, pageSize))).ToActionResult(this);

    [HttpGet("missing")]
    public IActionResult Missing() =>
        ((Result<int>)ResultError.NotFound("El registro no existe.")).ToActionResult(this);

    [HttpGet("conflict")]
    public IActionResult Conflicting() =>
        ((Result<int>)ResultError.Conflict("El registro tiene notas.")).ToActionResult(this);

    [HttpPost]
    [SuppressMessage("Performance", "CA1822", Justification = "MVC actions cannot be static.")]
    public IActionResult Create(Payload payload) => Ok(payload);

    public sealed record Payload(string Name);
}

public sealed class ProbeHandler : IQueryHandler<PageRequest, int>
{
    public Task<Result<int>> HandleAsync(PageRequest query, CancellationToken cancellationToken = default) =>
        Task.FromResult<Result<int>>(query.PageSize);
}
