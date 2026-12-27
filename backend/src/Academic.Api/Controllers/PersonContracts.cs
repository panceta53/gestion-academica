using System.Text.Json.Serialization;
using Academic.Application.Common.People;

namespace Academic.Api.Controllers;

// The names on the wire are the ones of docs/CONTRATOS.yaml.

/// <summary>A student or a teacher to store. The name is nullable so the validator reports it.</summary>
public sealed class PersonRequest
{
    [JsonPropertyName("nombre")]
    public string? Name { get; init; }
}

public sealed record PersonResponse(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("nombre")] string Name)
{
    public static PersonResponse From(Person person) => new(person.Id, person.Name);
}
