using Academic.Domain.Users;

namespace Academic.Application.Auth;

public sealed record SessionUser(int Id, string Email, UserRole Role, int? TeacherId, string? TeacherName)
{
    internal static SessionUser From(UserAccount account) =>
        new(account.Id, account.Email, account.Role, account.TeacherId, account.TeacherName);
}
