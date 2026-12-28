using System.Text.Json.Serialization;
using Academic.Application.Users;
using Academic.Domain.Users;

namespace Academic.Api.Controllers;

// The names on the wire are the ones of docs/CONTRATOS.yaml.

internal static class RoleNames
{
    private const string Administrator = "Administrador";
    private const string Teacher = "Profesor";

    public static string From(UserRole role) => role == UserRole.Administrator ? Administrator : Teacher;

    /// <summary>Anything but the two names answers <see langword="null"/>, which the validator reports.</summary>
    public static UserRole? Parse(string? name) => name switch
    {
        Administrator => UserRole.Administrator,
        Teacher => UserRole.Teacher,
        _ => null,
    };
}

/// <summary>A user to store. Everything is nullable so the validator reports what is missing.</summary>
public sealed class UserRequest
{
    [JsonPropertyName("correo")]
    public string? Email { get; init; }

    /// <summary>Required to create; when editing, empty keeps the current one.</summary>
    [JsonPropertyName("contrasena")]
    public string? Password { get; init; }

    [JsonPropertyName("rol")]
    public string? Role { get; init; }

    [JsonPropertyName("idProfesor")]
    public int? TeacherId { get; init; }
}

public sealed class UserStatusRequest
{
    [JsonPropertyName("activo")]
    public bool? IsActive { get; init; }
}

public sealed record UserResponse(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("correo")] string Email,
    [property: JsonPropertyName("rol")] string Role,
    [property: JsonPropertyName("idProfesor")] int? TeacherId,
    [property: JsonPropertyName("nombreProfesor")] string? TeacherName,
    [property: JsonPropertyName("activo")] bool IsActive)
{
    public static UserResponse From(UserDetails user) => new(
        user.Id, user.Email, RoleNames.From(user.Role), user.TeacherId, user.TeacherName, user.IsActive);
}
