namespace Academic.Domain.Users;

public sealed class User
{
    // For the persistence layer, which reads stored users as they are.
    private User()
    {
    }

    public User(string email, string passwordHash, UserRole role, int? teacherId)
    {
        if (!HasValidTeacherLink(role, teacherId))
        {
            throw new ArgumentException("A teacher account, and only that one, is linked to a teacher.", nameof(teacherId));
        }

        Email = NormalizeEmail(email);
        PasswordHash = passwordHash;
        Role = role;
        TeacherId = teacherId;
    }

    public int Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public int? TeacherId { get; private set; }

    public bool IsActive { get; private set; } = true;

    /// <summary>Emails are kept and compared in lower case (RN-13).</summary>
    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    /// <summary>RN-15: a teacher account has a teacher, an administrator has none.</summary>
    public static bool HasValidTeacherLink(UserRole role, int? teacherId) =>
        role == UserRole.Teacher == teacherId is not null;
}
