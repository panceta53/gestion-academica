using Academic.Api.Errors;
using Academic.Application.Common.Handlers;
using Academic.Application.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Api.Controllers;

// Both roles read the summary; the use case limits a teacher to their own grades (RN-07).
[ApiController]
[Route("api/panel")]
public sealed class DashboardController : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(
        [FromServices] IQueryHandler<GetDashboardQuery, DashboardSummary> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetDashboardQuery(), cancellationToken);

        return result.IsSuccess ? Ok(DashboardResponse.From(result.Value)) : result.ToActionResult(this);
    }
}
