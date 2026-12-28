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
public sealed class StudentsController : PeopleController
{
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

        return PageOfPeople(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(
        int id,
        [FromServices] IQueryHandler<GetStudentQuery, Person> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetStudentQuery(id), cancellationToken);

        return OnePerson(result);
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

        return CreatedPerson(result);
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

        return OnePerson(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Delete(
        int id,
        [FromServices] ICommandHandler<DeleteStudentCommand, int> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteStudentCommand(id), cancellationToken);

        return Deleted(result);
    }
}
