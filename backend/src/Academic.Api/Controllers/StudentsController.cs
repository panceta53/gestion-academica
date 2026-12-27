using Academic.Api.Errors;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Students;
using Academic.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Api.Controllers;

[ApiController]
[Route("api/estudiantes")]
public sealed class StudentsController : ControllerBase
{
    // Ample for a name of 100 characters, even with every one escaped.
    private const int MaxBodySize = 4 * 1024;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ListParameters parameters,
        [FromServices] IQueryHandler<ListStudentsQuery, PagedResult<Person>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ListStudentsQuery(
                new PageRequest(parameters.Page, parameters.PageSize),
                parameters.Search,
                parameters.SortBy,
                parameters.Direction),
            cancellationToken);

        return result.IsSuccess
            ? Ok(PageResponse.From(result.Value, PersonResponse.From))
            : result.ToActionResult(this);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(
        int id,
        [FromServices] IQueryHandler<GetStudentQuery, Person> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetStudentQuery(id), cancellationToken);

        return result.IsSuccess ? Ok(PersonResponse.From(result.Value)) : result.ToActionResult(this);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Create(
        PersonRequest request,
        [FromServices] ICommandHandler<CreateStudentCommand, Person> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateStudentCommand(request.Name), cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, PersonResponse.From(result.Value))
            : result.ToActionResult(this);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Update(
        int id,
        PersonRequest request,
        [FromServices] ICommandHandler<UpdateStudentCommand, Person> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new UpdateStudentCommand(id, request.Name), cancellationToken);

        return result.IsSuccess ? Ok(PersonResponse.From(result.Value)) : result.ToActionResult(this);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Delete(
        int id,
        [FromServices] ICommandHandler<DeleteStudentCommand, int> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteStudentCommand(id), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToActionResult(this);
    }
}
