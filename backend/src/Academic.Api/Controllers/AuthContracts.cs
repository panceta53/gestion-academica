using System.Text.Json.Serialization;
using Academic.Application.Auth;
using Academic.Domain.Users;

namespace Academic.Api.Controllers;

// The names on the wire are the ones of docs/CONTRATOS.yaml.

/// <summary>Credentials sent to sign in. Both are nullable so the validator reports what is missing.</summary>
public sealed class LoginRequest
{
    [JsonPropertyName("correo")]
    public string? Email { get; init; }

    [JsonPropertyName("contrasena")]
    public string? Password { get; init; }
}

public sealed record SessionResponse(
    [property: JsonPropertyName("expiraEn")] DateTimeOffset ExpiresAt,
    [property: JsonPropertyName("usuario")] SessionUserResponse User);

public sealed record SessionUserResponse(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("correo")] string Email,
    [property: JsonPropertyName("rol")] string Role,
    [property: JsonPropertyName("idProfesor")] int? TeacherId,
    [property: JsonPropertyName("nombreProfesor")] string? TeacherName)
{
    public static SessionUserResponse From(SessionUser user) => new(
        user.Id,
        user.Email,
        user.Role == UserRole.Administrator ? "Administrador" : "Profesor",
        user.TeacherId,
        user.TeacherName);
}
