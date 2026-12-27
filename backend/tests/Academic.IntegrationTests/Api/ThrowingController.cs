using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Academic.IntegrationTests.Api;

/// <summary>
/// Stands in for any endpoint that fails, so the error pipeline can be exercised over HTTP.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("test/failure")]
public sealed class ThrowingController : ControllerBase
{
    [HttpGet]
    [SuppressMessage("Performance", "CA1822", Justification = "MVC actions cannot be static.")]
    public IActionResult Get() => throw new InvalidOperationException("Host=db;Password=secret");
}
