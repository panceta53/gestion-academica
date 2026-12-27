using Academic.Domain.Users;

namespace Academic.Application.Auth;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>
    /// Checks a password against a stored hash. Without a hash it spends the same work and answers
    /// <see langword="false"/>, so that an unknown account cannot be told apart by its response time.
    /// </summary>
    bool Verify(string password, string? hash);
}

public interface ITokenIssuer
{
    SessionToken Issue(int userId);
}

public sealed record SessionToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>
/// The user of the current request, with the role and teacher read from the database (RN-16).
/// </summary>
public interface ICurrentUser
{
    int Id { get; }

    UserRole Role { get; }

    int? TeacherId { get; }
}

public interface IUserAccounts
{
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<UserAccount?> FindByIdAsync(int id, CancellationToken cancellationToken);
}

public sealed record UserAccount(
    int Id, string Email, string PasswordHash, UserRole Role, int? TeacherId, string? TeacherName, bool IsActive)
{
    // The hash never travels with a printed account.
    public override string ToString() => $"UserAccount {Id}";
}

/// <summary>
/// Limits the failed sign-in attempts of one origin (RN-12).
/// </summary>
public interface ILoginAttemptLimiter
{
    /// <summary>
    /// Takes one of the attempts of the origin, or answers <see langword="null"/> when the failed ones
    /// used them all up. While attempts still in progress hold the rest, it waits a bounded time for one
    /// of them to end. Taking it before the password is checked keeps simultaneous requests within the limit.
    /// </summary>
    Task<ILoginAttempt?> BeginAsync(string origin, CancellationToken cancellationToken);
}

/// <summary>
/// An attempt in progress. Disposing it gives it back, unless it was marked as failed.
/// </summary>
public interface ILoginAttempt : IDisposable
{
    void Fail();
}
