using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Academic.IntegrationTests.Auth;

public sealed class WriteCounter
{
    private int _writes;

    public int Writes => _writes;

    public void Add() => Interlocked.Increment(ref _writes);
}

/// <summary>
/// Stands in for the resources of later stories: it declares no authorization of its own on purpose.
/// </summary>
[ApiController]
[Route("test/secured")]
public sealed class SecuredController(WriteCounter counter) : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(counter.Writes);

    [HttpGet("admin")]
    [Authorize(Roles = "Administrator")]
    public IActionResult AdminOnly() => Ok(counter.Writes);

    [HttpPost]
    [HttpPut]
    [HttpPatch]
    [HttpDelete]
    public IActionResult Write()
    {
        counter.Add();
        return NoContent();
    }
}
