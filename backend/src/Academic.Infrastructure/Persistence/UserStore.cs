using System.Linq.Expressions;
using Academic.Application.Common.Paging;
using Academic.Application.Users;
using Academic.Domain.Users;
using Academic.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academic.Infrastructure.Persistence;

internal sealed class UserStore(AcademicDbContext context) : IUserStore
{
    /// <summary>Any number, as long as no other advisory lock of the database uses it.</summary>
    private const long AdministratorsLock = 7_411_001;

    public Task<PagedResult<UserDetails>> ListAsync(ListUsersQuery query, CancellationToken cancellationToken)
    {
        var users = context.Users.AsNoTracking();
        if (query.Search?.Trim() is { Length: > 0 } search)
        {
            var pattern = LikePattern.Containing(search);
            users = users.Where(user => EF.Functions.ILike(user.Email, pattern, LikePattern.Escape));
        }

        var descending = query.Direction == ListQuery.Descending;
        var ordered = query.SortBy switch
        {
            ListUsersQuery.SortById => descending
                ? users.OrderByDescending(user => user.Id)
                : users.OrderBy(user => user.Id),
            ListUsersQuery.SortByRole => descending
                ? users.OrderByDescending(user => user.Role)
                : users.OrderBy(user => user.Role),
            _ => descending
                ? users.OrderByDescending(user => user.Email)
                : users.OrderBy(user => user.Email),
        };

        return ordered.ThenBy(user => user.Id)
            .ToPagedResultAsync(query.Paging, Details(), cancellationToken);
    }

    public Task<UserDetails?> FindAsync(int id, CancellationToken cancellationToken) =>
        context.Users.AsNoTracking()
            .Where(user => user.Id == id)
            .Select(Details())
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<(UserWrite Outcome, int Id)> AddAsync(User user, CancellationToken cancellationToken)
    {
        context.Users.Add(user);
        try
        {
            await context.SaveChangesAsync(cancellationToken);

            return (UserWrite.Saved, user.Id);
        }
        catch (DbUpdateException exception) when (Refusal(exception.InnerException) is { } refusal)
        {
            return (refusal, 0);
        }
    }

    public async Task<UserWrite> UpdateAsync(int id, UserChanges changes, CancellationToken cancellationToken)
    {
        Task<int> WriteAsync() => context.Users.Where(user => user.Id == id).ExecuteUpdateAsync(
            set => set
                .SetProperty(user => user.Email, changes.Email)
                .SetProperty(user => user.Role, changes.Role)
                .SetProperty(user => user.TeacherId, changes.TeacherId)
                .SetProperty(user => user.PasswordHash, user => changes.PasswordHash ?? user.PasswordHash),
            cancellationToken);

        try
        {
            return changes.Role == UserRole.Administrator
                ? Written(await WriteAsync())
                : await KeepingAnAdministratorAsync(id, WriteAsync, cancellationToken);
        }
        catch (PostgresException exception) when (Refusal(exception) is { } refusal)
        {
            return refusal;
        }
    }

    public async Task<UserWrite> SetActiveAsync(int id, bool active, CancellationToken cancellationToken)
    {
        Task<int> WriteAsync() => context.Users.Where(user => user.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(user => user.IsActive, active), cancellationToken);

        return active
            ? Written(await WriteAsync())
            : await KeepingAnAdministratorAsync(id, WriteAsync, cancellationToken);
    }

    // For the writes that can take an administrator away. The request of who asks was accepted while
    // they still were one, but two administrators can remove each other at the same time.
    private async Task<UserWrite> KeepingAnAdministratorAsync(
        int id, Func<Task<int>> write, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // One at a time: otherwise each would still see the administrator the other is removing.
        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock({AdministratorsLock})", cancellationToken);
        var written = Written(await write());
        if (written == UserWrite.Saved
            && !await context.Users.AnyAsync(
                user => user.IsActive && user.Role == UserRole.Administrator, cancellationToken))
        {
            return UserWrite.LastAdministrator;
        }

        await transaction.CommitAsync(cancellationToken);

        return written;
    }

    private static UserWrite Written(int rows) => rows > 0 ? UserWrite.Saved : UserWrite.NotFound;

    private Expression<Func<User, UserDetails>> Details() => user => new UserDetails(
        user.Id,
        user.Email,
        user.Role,
        user.TeacherId,
        context.Teachers.Where(teacher => teacher.Id == user.TeacherId).Select(teacher => teacher.Name)
            .FirstOrDefault(),
        user.IsActive);

    // The constraints decide, so that simultaneous writes cannot get past a previous check.
    private static UserWrite? Refusal(Exception? exception) => exception switch
    {
        PostgresException { ConstraintName: UserConfiguration.UniqueEmail } => UserWrite.DuplicateEmail,
        PostgresException { ConstraintName: UserConfiguration.UniqueTeacher } => UserWrite.TeacherTaken,
        PostgresException { ConstraintName: UserConfiguration.TeacherForeignKey } => UserWrite.TeacherMissing,
        _ => null,
    };
}
