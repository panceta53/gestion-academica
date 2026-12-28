using System.Text.RegularExpressions;
using Academic.Application.Auth;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.Results;
using Academic.Domain.Users;
using FluentValidation;

namespace Academic.Application.Users;

public sealed record ListUsersQuery(PageRequest Paging, string? Search, string? SortBy, string? Direction)
    : ListQuery(Paging, Search, SortBy, Direction)
{
    public const string SortByEmail = "correo";
    public const string SortByRole = "rol";
    public const string SortById = "id";
}

public sealed record GetUserQuery(int Id);

/// <summary>What creating and editing a user carry alike.</summary>
public interface IUserCommand
{
    string? Email { get; }

    string? Password { get; }

    UserRole? Role { get; }

    int? TeacherId { get; }
}

// Not records: a printed command must not show the password.
public sealed class CreateUserCommand(string? email, string? password, UserRole? role, int? teacherId) : IUserCommand
{
    public string? Email { get; } = email;

    public string? Password { get; } = password;

    public UserRole? Role { get; } = role;

    public int? TeacherId { get; } = teacherId;
}

/// <summary>An empty password keeps the current one.</summary>
public sealed class UpdateUserCommand(int id, string? email, string? password, UserRole? role, int? teacherId)
    : IUserCommand
{
    public int Id { get; } = id;

    public string? Email { get; } = email;

    public string? Password { get; } = password;

    public UserRole? Role { get; } = role;

    public int? TeacherId { get; } = teacherId;
}

/// <summary>Answers the id of the user.</summary>
public sealed record SetUserStatusCommand(int Id, bool? IsActive);

internal sealed class ListUsersQueryValidator()
    : ListQueryValidator<ListUsersQuery>(ListUsersQuery.SortByEmail, ListUsersQuery.SortByRole, ListUsersQuery.SortById);

internal static partial class UserRules
{
    public const string TeacherMessage = "Seleccione el profesor vinculado.";

    private const string EmailMessage = "Ingrese un correo válido.";
    private const string PasswordMessage =
        "La contraseña debe tener entre 8 y 64 caracteres, con letras y números.";

    private const int MaxEmailLength = 254;

    // The pattern of the email validator of Angular, so that both sides agree. It only takes ASCII,
    // which also keeps the lower case of .NET and the one of the database from differing.
    [GeneratedRegex(
        @"^(?=.{1,64}@)[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+(\.[a-zA-Z0-9!#$%&'*+/=?^_`{|}~-]+)*"
        + @"@[a-zA-Z0-9]([a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?(\.[a-zA-Z0-9]([a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?)*\z")]
    private static partial Regex EmailPattern();

    // RN-14: 8 to 64 printable ASCII characters, with at least one letter and one number.
    [GeneratedRegex(@"^(?=.*[A-Za-z])(?=.*[0-9])[\x20-\x7E]{8,64}\z")]
    private static partial Regex PasswordPattern();

    public static void Apply<TCommand>(AbstractValidator<TCommand> validator, bool passwordRequired)
        where TCommand : IUserCommand
    {
        validator.RuleFor(command => command.Email)
            .Must(email => email?.Trim() is { Length: <= MaxEmailLength } trimmed && EmailPattern().IsMatch(trimmed))
            .WithMessage(EmailMessage)
            .OverridePropertyName("correo");
        validator.RuleFor(command => command.Password)
            .Must(password => string.IsNullOrEmpty(password)
                ? !passwordRequired
                : PasswordPattern().IsMatch(password))
            .WithMessage(PasswordMessage)
            .OverridePropertyName("contrasena");
        validator.RuleFor(command => command.Role)
            .NotNull().WithMessage("Seleccione un rol.")
            .OverridePropertyName("rol");

        // RN-15. Whether the teacher exists and is free is decided by the database when writing.
        validator.RuleFor(command => command.TeacherId)
            .Must((command, teacherId) => User.HasValidTeacherLink(command.Role!.Value, teacherId))
            .WithMessage(command => command.Role == UserRole.Teacher
                ? TeacherMessage
                : "Un administrador no admite profesor vinculado.")
            .When(command => command.Role is not null)
            .OverridePropertyName("idProfesor");
    }
}

internal sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator() => UserRules.Apply(this, passwordRequired: true);
}

internal sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator() => UserRules.Apply(this, passwordRequired: false);
}

internal sealed class SetUserStatusCommandValidator : AbstractValidator<SetUserStatusCommand>
{
    public SetUserStatusCommandValidator() =>
        RuleFor(command => command.IsActive)
            .NotNull().WithMessage("Indique si el usuario queda activo.")
            .OverridePropertyName("activo");
}

public sealed class ListUsersHandler(IUserStore users)
    : IQueryHandler<ListUsersQuery, PagedResult<UserDetails>>
{
    public async Task<Result<PagedResult<UserDetails>>> HandleAsync(
        ListUsersQuery query, CancellationToken cancellationToken = default) =>
        await users.ListAsync(query, cancellationToken);
}

public sealed class GetUserHandler(IUserStore users) : IQueryHandler<GetUserQuery, UserDetails>
{
    public async Task<Result<UserDetails>> HandleAsync(
        GetUserQuery query, CancellationToken cancellationToken = default) =>
        await users.FindAsync(query.Id, cancellationToken) is { } user ? user : UserWrites.Missing;
}

public sealed class CreateUserHandler(IUserStore users, IPasswordHasher hasher)
    : ICommandHandler<CreateUserCommand, UserDetails>
{
    public async Task<Result<UserDetails>> HandleAsync(
        CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        var user = new User(
            command.Email!, hasher.Hash(command.Password!), command.Role!.Value, command.TeacherId);
        var (outcome, id) = await users.AddAsync(user, cancellationToken);

        return await UserWrites.ResultAsync(users, outcome, id, cancellationToken);
    }
}

public sealed class UpdateUserHandler(IUserStore users, IPasswordHasher hasher, ICurrentUser currentUser)
    : ICommandHandler<UpdateUserCommand, UserDetails>
{
    public async Task<Result<UserDetails>> HandleAsync(
        UpdateUserCommand command, CancellationToken cancellationToken = default)
    {
        var role = command.Role!.Value;

        // RN-17
        if (command.Id == currentUser.Id && role != currentUser.Role)
        {
            return UserWrites.OwnAccount;
        }

        var changes = new UserChanges(
            User.NormalizeEmail(command.Email!),
            role,
            command.TeacherId,
            string.IsNullOrEmpty(command.Password) ? null : hasher.Hash(command.Password));
        var outcome = await users.UpdateAsync(command.Id, changes, cancellationToken);

        return await UserWrites.ResultAsync(users, outcome, command.Id, cancellationToken);
    }
}

public sealed class SetUserStatusHandler(IUserStore users, ICurrentUser currentUser)
    : ICommandHandler<SetUserStatusCommand, int>
{
    public async Task<Result<int>> HandleAsync(
        SetUserStatusCommand command, CancellationToken cancellationToken = default)
    {
        var active = command.IsActive!.Value;

        // RN-17
        if (command.Id == currentUser.Id && !active)
        {
            return UserWrites.OwnAccount;
        }

        var outcome = await users.SetActiveAsync(command.Id, active, cancellationToken);

        return outcome == UserWrite.Saved ? command.Id : UserWrites.Failure(outcome);
    }
}

internal static class UserWrites
{
    public static ResultError Missing { get; } = ResultError.NotFound("El registro ya no existe.");

    public static ResultError OwnAccount { get; } =
        ResultError.Conflict("No puede modificar su propio rol ni desactivarse.");

    public static async Task<Result<UserDetails>> ResultAsync(
        IUserStore users, UserWrite outcome, int id, CancellationToken cancellationToken)
    {
        if (outcome != UserWrite.Saved)
        {
            return Failure(outcome);
        }

        return await users.FindAsync(id, cancellationToken) is { } user ? user : Missing;
    }

    public static ResultError Failure(UserWrite outcome) => outcome switch
    {
        UserWrite.NotFound => Missing,
        UserWrite.DuplicateEmail => ResultError.Conflict("El correo ya está registrado."),
        UserWrite.TeacherTaken => ResultError.Conflict("El profesor ya está vinculado a otro usuario."),
        UserWrite.TeacherMissing => ResultError.Validation(
            new Dictionary<string, string[]> { ["idProfesor"] = [UserRules.TeacherMessage] }),
        UserWrite.LastAdministrator => ResultError.Conflict("Debe quedar al menos un administrador activo."),
        _ => throw new InvalidOperationException($"Unexpected outcome: {outcome}."),
    };
}
