using Academic.Application.Common.Handlers;
using Academic.Application.Common.Results;
using Academic.Domain.Users;
using FluentValidation;

namespace Academic.Application.Auth;

// Not a record: a printed command must not show the password.
public sealed class LoginCommand(string? email, string? password, string origin)
{
    public string? Email { get; } = email;

    public string? Password { get; } = password;

    public string Origin { get; } = origin;
}

public sealed record LoginResult(SessionToken Token, SessionUser User);

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    // The width of the stored email, and the longest password an account can have (RN-14).
    private const int MaxEmailLength = 254;
    private const int MaxPasswordLength = 64;

    public LoginCommandValidator()
    {
        // The database rejects some control characters, such as NUL, with an error of its own.
        RuleFor(command => command.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("El correo es obligatorio.")
            .MaximumLength(MaxEmailLength).WithMessage("El correo no puede superar 254 caracteres.")
            .Must(email => !email!.Any(char.IsControl)).WithMessage("El correo no es válido.")
            .OverridePropertyName("correo");
        RuleFor(command => command.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MaximumLength(MaxPasswordLength).WithMessage("La contraseña no puede superar 64 caracteres.")
            .OverridePropertyName("contrasena");
    }
}

public sealed class LoginHandler(
    IUserAccounts accounts, IPasswordHasher hasher, ITokenIssuer issuer, ILoginAttemptLimiter limiter)
    : ICommandHandler<LoginCommand, LoginResult>
{
    public async Task<Result<LoginResult>> HandleAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        using var attempt = await limiter.BeginAsync(command.Origin, cancellationToken);
        if (attempt is null)
        {
            return ResultError.TooManyRequests("Demasiados intentos. Espere un minuto e intente de nuevo.");
        }

        var account = await accounts.FindByEmailAsync(User.NormalizeEmail(command.Email!), cancellationToken);

        // Verified before looking at the account, so every rejection costs the same time.
        var matches = hasher.Verify(command.Password!, account?.PasswordHash);
        if (account is not { IsActive: true } || !matches)
        {
            attempt.Fail();
            return ResultError.Unauthorized("Correo o contraseña incorrectos.");
        }

        return new LoginResult(issuer.Issue(account.Id), SessionUser.From(account));
    }
}
