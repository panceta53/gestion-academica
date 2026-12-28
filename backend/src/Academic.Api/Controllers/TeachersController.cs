using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Teachers;
using Academic.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Api.Controllers;

[ApiController]
[Route("api/profesores")]
public sealed class TeachersController : PeopleController
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ListParameters parameters,
        [FromQuery(Name = "sinUsuario")] bool withoutUser,
        [FromServices] IQueryHandler<ListTeachersQuery, PagedResult<Person>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ListTeachersQuery(
                new PageRequest(parameters.Page, parameters.PageSize),
                parameters.Search,
                parameters.SortBy,
                parameters.Direction,
                withoutUser),
            cancellationToken);

        return PageOfPeople(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(
        int id,
        [FromServices] IQueryHandler<GetTeacherQuery, Person> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetTeacherQuery(id), cancellationToken);

        return OnePerson(result);
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Create(
        PersonRequest request,
        [FromServices] ICommandHandler<CreateTeacherCommand, Person> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateTeacherCommand(request.Name), cancellationToken);

        return CreatedPerson(result);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Update(
        int id,
        PersonRequest request,
        [FromServices] ICommandHandler<UpdateTeacherCommand, Person> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new UpdateTeacherCommand(id, request.Name), cancellationToken);

        return OnePerson(result);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = nameof(UserRole.Administrator))]
    public async Task<IActionResult> Delete(
        int id,
        [FromServices] ICommandHandler<DeleteTeacherCommand, int> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteTeacherCommand(id), cancellationToken);

        return Deleted(result);
    }
}
