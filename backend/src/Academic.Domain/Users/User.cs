namespace Academic.Domain.Users;

public sealed class User
{
    public int Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public int? TeacherId { get; private set; }

    public bool IsActive { get; private set; } = true;
}
