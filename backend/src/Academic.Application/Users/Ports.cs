using Academic.Application.Common.Paging;
using Academic.Domain.Users;

namespace Academic.Application.Users;

/// <summary>A user as it is read: the password hash is not part of it.</summary>
public sealed record UserDetails(
    int Id, string Email, UserRole Role, int? TeacherId, string? TeacherName, bool IsActive);

/// <summary>What an edit stores. Without a password hash the stored one is kept.</summary>
public sealed record UserChanges(string Email, UserRole Role, int? TeacherId, string? PasswordHash)
{
    // The hash never travels with a printed change.
    public override string ToString() => nameof(UserChanges);
}

/// <summary>What happened when a user was written.</summary>
public enum UserWrite
{
    Saved,
    NotFound,

    /// <summary>Another account has the email (RN-13).</summary>
    DuplicateEmail,

    /// <summary>Another account belongs to the teacher (RN-15).</summary>
    TeacherTaken,

    TeacherMissing,

    /// <summary>The write would have left no active administrator.</summary>
    LastAdministrator,
}

public interface IUserStore
{
    Task<PagedResult<UserDetails>> ListAsync(ListUsersQuery query, CancellationToken cancellationToken);

    Task<UserDetails?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>The id is only meaningful when the user was saved.</summary>
    Task<(UserWrite Outcome, int Id)> AddAsync(User user, CancellationToken cancellationToken);

    /// <summary>Also refuses to take the role from the last active administrator.</summary>
    Task<UserWrite> UpdateAsync(int id, UserChanges changes, CancellationToken cancellationToken);

    /// <summary>Also refuses to deactivate the last active administrator.</summary>
    Task<UserWrite> SetActiveAsync(int id, bool active, CancellationToken cancellationToken);
}
