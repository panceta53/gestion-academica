using Academic.Application.Common.Paging;
using Academic.Application.Grades;
using Academic.Domain.Grades;
using Academic.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Academic.Infrastructure.Persistence;

internal sealed class GradeStore(AcademicDbContext context) : IGradeStore
{
    public Task<PagedResult<GradeDetails>> ListAsync(ListGradesQuery query, CancellationToken cancellationToken)
    {
        var grades = context.Grades.AsNoTracking();
        if (query.StudentId is { } studentId)
        {
            grades = grades.Where(grade => grade.StudentId == studentId);
        }

        if (query.TeacherId is { } teacherId)
        {
            grades = grades.Where(grade => grade.TeacherId == teacherId);
        }

        if (query.MinimumValue is { } minimum)
        {
            grades = grades.Where(grade => grade.Value >= minimum);
        }

        if (query.MaximumValue is { } maximum)
        {
            grades = grades.Where(grade => grade.Value <= maximum);
        }

        if (query.Search?.Trim() is { Length: > 0 } search)
        {
            var pattern = LikePattern.Containing(search);
            grades = grades.Where(grade => EF.Functions.ILike(grade.Name, pattern, LikePattern.Escape));
        }

        var rows = Join(grades);

        // Without an order the newest come first.
        var descending = query.Direction == ListQuery.Descending || (query.SortBy is null && query.Direction is null);
        var ordered = query.SortBy switch
        {
            ListGradesQuery.SortByName => descending
                ? rows.OrderByDescending(row => EF.Functions.Collate(row.Grade.Name, Collations.Spanish))
                : rows.OrderBy(row => EF.Functions.Collate(row.Grade.Name, Collations.Spanish)),
            ListGradesQuery.SortByStudent => descending
                ? rows.OrderByDescending(row => EF.Functions.Collate(row.Student.Name, Collations.Spanish))
                : rows.OrderBy(row => EF.Functions.Collate(row.Student.Name, Collations.Spanish)),
            ListGradesQuery.SortByTeacher => descending
                ? rows.OrderByDescending(row => EF.Functions.Collate(row.Teacher.Name, Collations.Spanish))
                : rows.OrderBy(row => EF.Functions.Collate(row.Teacher.Name, Collations.Spanish)),
            ListGradesQuery.SortByValue => descending
                ? rows.OrderByDescending(row => row.Grade.Value)
                : rows.OrderBy(row => row.Grade.Value),
            _ => descending
                ? rows.OrderByDescending(row => row.Grade.Id)
                : rows.OrderBy(row => row.Grade.Id),
        };

        return ordered.ThenBy(row => row.Grade.Id).ToPagedResultAsync(
            query.Paging,
            row => new GradeDetails(
                row.Grade.Id, row.Grade.Name, row.Teacher.Id, row.Teacher.Name,
                row.Student.Id, row.Student.Name, row.Grade.Value),
            cancellationToken);
    }

    public Task<GradeDetails?> FindAsync(int id, CancellationToken cancellationToken) =>
        Join(context.Grades.AsNoTracking().Where(grade => grade.Id == id))
            .Select(row => new GradeDetails(
                row.Grade.Id, row.Grade.Name, row.Teacher.Id, row.Teacher.Name,
                row.Student.Id, row.Student.Name, row.Grade.Value))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<(GradeWrite Outcome, int Id)> AddAsync(Grade grade, CancellationToken cancellationToken)
    {
        context.Grades.Add(grade);
        try
        {
            await context.SaveChangesAsync(cancellationToken);

            return (GradeWrite.Saved, grade.Id);
        }
        catch (DbUpdateException exception) when (Refusal(exception.InnerException) is { } refusal)
        {
            return (refusal, 0);
        }
    }

    public async Task<GradeWrite> UpdateAsync(
        int id, Grade grade, int? ownerId, CancellationToken cancellationToken)
    {
        try
        {
            var updated = await Writable(id, ownerId).ExecuteUpdateAsync(
                set => set
                    .SetProperty(stored => stored.Name, grade.Name)
                    .SetProperty(stored => stored.TeacherId, grade.TeacherId)
                    .SetProperty(stored => stored.StudentId, grade.StudentId)
                    .SetProperty(stored => stored.Value, grade.Value),
                cancellationToken);

            return updated > 0 ? GradeWrite.Saved : GradeWrite.NotFound;
        }
        catch (PostgresException exception) when (Refusal(exception) is { } refusal)
        {
            return refusal;
        }
    }

    public async Task<bool> DeleteAsync(int id, int? ownerId, CancellationToken cancellationToken) =>
        await Writable(id, ownerId).ExecuteDeleteAsync(cancellationToken) > 0;

    private IQueryable<Grade> Writable(int id, int? ownerId) =>
        context.Grades.Where(grade => grade.Id == id && (ownerId == null || grade.TeacherId == ownerId));

    private IQueryable<GradeRow> Join(IQueryable<Grade> grades) =>
        from grade in grades
        join student in context.Students on grade.StudentId equals student.Id
        join teacher in context.Teachers on grade.TeacherId equals teacher.Id
        select new GradeRow { Grade = grade, Student = student, Teacher = teacher };

    // The constraints are the last line of defense against what changed after the checks.
    private static GradeWrite? Refusal(Exception? exception) => exception switch
    {
        PostgresException { ConstraintName: GradeConfiguration.UniqueName } => GradeWrite.Duplicate,
        PostgresException { ConstraintName: GradeConfiguration.StudentForeignKey } => GradeWrite.StudentMissing,
        PostgresException { ConstraintName: GradeConfiguration.TeacherForeignKey } => GradeWrite.TeacherMissing,
        _ => null,
    };

    private sealed class GradeRow
    {
        public required Grade Grade { get; init; }

        public required Domain.Students.Student Student { get; init; }

        public required Domain.Teachers.Teacher Teacher { get; init; }
    }
}
