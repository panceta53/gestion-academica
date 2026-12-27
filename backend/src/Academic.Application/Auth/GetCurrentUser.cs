using Academic.Application.Common.Handlers;
using Academic.Application.Common.Results;

namespace Academic.Application.Auth;

public sealed record GetCurrentUserQuery;

public sealed class GetCurrentUserHandler(ICurrentUser currentUser, IUserAccounts accounts)
    : IQueryHandler<GetCurrentUserQuery, SessionUser>
{
    public async Task<Result<SessionUser>> HandleAsync(
        GetCurrentUserQuery query, CancellationToken cancellationToken = default) =>
        await accounts.FindByIdAsync(currentUser.Id, cancellationToken) is { IsActive: true } account
            ? SessionUser.From(account)
            : ResultError.Unauthorized("Sesión no válida.");
}
