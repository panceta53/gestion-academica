using Academic.Api.Errors;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace Academic.Api.Controllers;

/// <summary>
/// The answers students and teachers share.
/// </summary>
public abstract class PeopleController : ControllerBase
{
    // Ample for a name of 100 characters, even with every one escaped.
    protected const int MaxBodySize = 4 * 1024;

    protected IActionResult PageOfPeople(Result<PagedResult<Person>> result) =>
        result.IsSuccess
            ? Ok(PageResponse.From(result.Value, PersonResponse.From))
            : result.ToActionResult(this);

    protected IActionResult OnePerson(Result<Person> result) =>
        result.IsSuccess ? Ok(PersonResponse.From(result.Value)) : result.ToActionResult(this);

    /// <summary>201 with the location of the action named <c>Get</c>.</summary>
    protected IActionResult CreatedPerson(Result<Person> result) =>
        result.IsSuccess
            ? CreatedAtAction("Get", new { id = result.Value.Id }, PersonResponse.From(result.Value))
            : result.ToActionResult(this);

    protected IActionResult Deleted(Result<int> result) =>
        result.IsSuccess ? NoContent() : result.ToActionResult(this);
}
