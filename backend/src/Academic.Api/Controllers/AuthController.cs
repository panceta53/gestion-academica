using System.Net;
using System.Net.Sockets;
using Academic.Api.Auth;
using Academic.Api.Errors;
using Academic.Application.Auth;
using Academic.Application.Common.Handlers;
using Academic.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Academic.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    // Ample for the credentials; anyone can call this, so nothing bigger is read.
    [RequestSizeLimit(4 * 1024)]
    public async Task<IActionResult> Login(
        LoginRequest request,
        [FromServices] ICommandHandler<LoginCommand, LoginResult> handler,
        [FromServices] IOptions<JwtOptions> jwt,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(
            new LoginCommand(request.Email, request.Password, Origin()), cancellationToken);
        if (!result.IsSuccess)
        {
            return result.ToActionResult(this);
        }

        var (token, user) = result.Value;
        Response.Cookies.Append(SessionCookie.Name, token.Value, SessionCookie.Options(jwt.Value.SessionLifetime));
        return Ok(new SessionResponse(token.ExpiresAt, SessionUserResponse.From(user)));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(SessionCookie.Name, SessionCookie.Options());
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me(
        [FromServices] IQueryHandler<GetCurrentUserQuery, SessionUser> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetCurrentUserQuery(), cancellationToken);
        return result.IsSuccess ? Ok(SessionUserResponse.From(result.Value)) : result.ToActionResult(this);
    }

    // The address the attempts are counted against (RN-12).
    private string Origin() => HttpContext.Connection.RemoteIpAddress switch
    {
        null => "unknown",
        { IsIPv4MappedToIPv6: true } address => address.MapToIPv4().ToString(),
        { AddressFamily: AddressFamily.InterNetworkV6 } address => Subnet(address),
        var address => address.ToString(),
    };

    // A subscriber gets a whole /64, so counting single addresses would limit nothing.
    private static string Subnet(IPAddress address)
    {
        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, 8, 8);
        return $"{new IPAddress(bytes)}/64";
    }
}
