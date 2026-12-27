using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Students;
using Academic.Domain.Students;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academic.Infrastructure.Persistence;

internal sealed class StudentStore(AcademicDbContext context) : IStudentStore
{
    public Task<PagedResult<Person>> ListAsync(ListStudentsQuery query, CancellationToken cancellationToken)
    {
        var students = context.Students.AsNoTracking();
        if (query.Search?.Trim() is { Length: > 0 } search)
        {
            var pattern = LikePattern.Containing(search);
            students = students.Where(student => EF.Functions.ILike(student.Name, pattern, LikePattern.Escape));
        }

        var descending = query.Direction == ListQuery.Descending;
        var ordered = (query.SortBy, descending) switch
        {
            (ListStudentsQuery.SortById, false) => students.OrderBy(student => student.Id),
            (ListStudentsQuery.SortById, true) => students.OrderByDescending(student => student.Id),
            (_, false) => students.OrderBy(student => EF.Functions.Collate(student.Name, Collations.Spanish)).ThenBy(student => student.Id),
            (_, true) => students
                .OrderByDescending(student => EF.Functions.Collate(student.Name, Collations.Spanish)).ThenBy(student => student.Id),
        };

        return ordered.ToPagedResultAsync(
            query.Paging, student => new Person(student.Id, student.Name), cancellationToken);
    }

    public Task<Person?> FindAsync(int id, CancellationToken cancellationToken) =>
        context.Students.AsNoTracking()
            .Where(student => student.Id == id)
            .Select(student => new Person(student.Id, student.Name))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<int> AddAsync(Student student, CancellationToken cancellationToken)
    {
        context.Students.Add(student);
        await context.SaveChangesAsync(cancellationToken);

        return student.Id;
    }

    // One statement, so a student deleted meanwhile is simply not found. The last edit wins.
    public async Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken) =>
        await context.Students.Where(student => student.Id == id)
            .ExecuteUpdateAsync(set => set.SetProperty(student => student.Name, name), cancellationToken) > 0;

    public Task<int> CountGradesAsync(int id, CancellationToken cancellationToken) =>
        context.Grades.CountAsync(grade => grade.StudentId == id, cancellationToken);

    public async Task<DeleteOutcome> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await context.Students.Where(student => student.Id == id)
                .ExecuteDeleteAsync(cancellationToken);

            return deleted > 0 ? DeleteOutcome.Deleted : DeleteOutcome.NotFound;
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return DeleteOutcome.InUse;
        }
    }
}
