using Academic.Api.Errors;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.Results;
using Academic.Application.Grades;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Api.Controllers;

// Both roles use these endpoints; what each one may touch is decided by the use cases (RN-07).
[ApiController]
[Route("api/notas")]
public sealed class GradesController : ControllerBase
{
    // Ample for a name of 100 characters, even with every one escaped.
    private const int MaxBodySize = 4 * 1024;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ListParameters parameters,
        [FromQuery] GradeFilters filters,
        [FromServices] IQueryHandler<ListGradesQuery, PagedResult<GradeDetails>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ListGradesQuery(
                new PageRequest(parameters.Page, parameters.PageSize),
                parameters.Search,
                parameters.SortBy,
                parameters.Direction,
                filters.StudentId,
                filters.TeacherId,
                filters.MinimumValue,
                filters.MaximumValue),
            cancellationToken);

        return result.IsSuccess
            ? Ok(PageResponse.From(result.Value, GradeResponse.From))
            : result.ToActionResult(this);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(
        int id,
        [FromServices] IQueryHandler<GetGradeQuery, GradeDetails> handler,
        CancellationToken cancellationToken) =>
        OneGrade(await handler.HandleAsync(new GetGradeQuery(id), cancellationToken));

    [HttpPost]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Create(
        GradeRequest request,
        [FromServices] ICommandHandler<CreateGradeCommand, GradeDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateGradeCommand(request.Name, request.StudentId, request.TeacherId, request.Value),
            cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, GradeResponse.From(result.Value))
            : result.ToActionResult(this);
    }

    [HttpPut("{id:int}")]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Update(
        int id,
        GradeRequest request,
        [FromServices] ICommandHandler<UpdateGradeCommand, GradeDetails> handler,
        CancellationToken cancellationToken) =>
        OneGrade(await handler.HandleAsync(
            new UpdateGradeCommand(id, request.Name, request.StudentId, request.TeacherId, request.Value),
            cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        [FromServices] ICommandHandler<DeleteGradeCommand, int> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteGradeCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToActionResult(this);
    }

    private IActionResult OneGrade(Result<GradeDetails> result) =>
        result.IsSuccess ? Ok(GradeResponse.From(result.Value)) : result.ToActionResult(this);
}
