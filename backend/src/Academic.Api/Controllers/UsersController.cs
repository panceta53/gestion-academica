using Academic.Api.Errors;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.Results;
using Academic.Application.Users;
using Academic.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = nameof(UserRole.Administrator))]
public sealed class UsersController : ControllerBase
{
    // Ample for an email of 254 characters and a password of 64, even with every one escaped.
    private const int MaxBodySize = 4 * 1024;

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] ListParameters parameters,
        [FromServices] IQueryHandler<ListUsersQuery, PagedResult<UserDetails>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new ListUsersQuery(
                new PageRequest(parameters.Page, parameters.PageSize),
                parameters.Search,
                parameters.SortBy,
                parameters.Direction),
            cancellationToken);

        return result.IsSuccess
            ? Ok(PageResponse.From(result.Value, UserResponse.From))
            : result.ToActionResult(this);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(
        int id,
        [FromServices] IQueryHandler<GetUserQuery, UserDetails> handler,
        CancellationToken cancellationToken) =>
        OneUser(await handler.HandleAsync(new GetUserQuery(id), cancellationToken));

    [HttpPost]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Create(
        UserRequest request,
        [FromServices] ICommandHandler<CreateUserCommand, UserDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new CreateUserCommand(
                request.Email, request.Password, RoleNames.Parse(request.Role), request.TeacherId),
            cancellationToken);

        return result.IsSuccess
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, UserResponse.From(result.Value))
            : result.ToActionResult(this);
    }

    [HttpPut("{id:int}")]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> Update(
        int id,
        UserRequest request,
        [FromServices] ICommandHandler<UpdateUserCommand, UserDetails> handler,
        CancellationToken cancellationToken) =>
        OneUser(await handler.HandleAsync(
            new UpdateUserCommand(
                id, request.Email, request.Password, RoleNames.Parse(request.Role), request.TeacherId),
            cancellationToken));

    [HttpPatch("{id:int}/estado")]
    [RequestSizeLimit(MaxBodySize)]
    public async Task<IActionResult> SetStatus(
        int id,
        UserStatusRequest request,
        [FromServices] ICommandHandler<SetUserStatusCommand, int> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new SetUserStatusCommand(id, request.IsActive), cancellationToken);

        return result.IsSuccess ? NoContent() : result.ToActionResult(this);
    }

    private IActionResult OneUser(Result<UserDetails> result) =>
        result.IsSuccess ? Ok(UserResponse.From(result.Value)) : result.ToActionResult(this);
}
