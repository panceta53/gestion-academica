using Academic.Application.Auth;
using Academic.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Academic.Infrastructure.Persistence;

internal sealed class UserAccounts(AcademicDbContext context) : IUserAccounts
{
    public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        SingleAsync(context.Users.Where(user => user.Email == email), cancellationToken);

    public Task<UserAccount?> FindByIdAsync(int id, CancellationToken cancellationToken) =>
        SingleAsync(context.Users.Where(user => user.Id == id), cancellationToken);

    private Task<UserAccount?> SingleAsync(IQueryable<User> users, CancellationToken cancellationToken) =>
        users.Select(user => new UserAccount(
                user.Id,
                user.Email,
                user.PasswordHash,
                user.Role,
                user.TeacherId,
                context.Teachers.Where(teacher => teacher.Id == user.TeacherId).Select(teacher => teacher.Name).FirstOrDefault(),
                user.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
}
