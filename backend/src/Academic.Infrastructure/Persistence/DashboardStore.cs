using Academic.Application.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace Academic.Infrastructure.Persistence;

internal sealed class DashboardStore(AcademicDbContext context) : IDashboardStore
{
    private const int ListSize = 5;

    public async Task<DashboardSummary> SummarizeAsync(int? ownerId, CancellationToken cancellationToken)
    {
        var grades = context.Grades.AsNoTracking()
            .Where(grade => ownerId == null || grade.TeacherId == ownerId);

        // Rounded in the database, so that students shown with the same average are ordered by name.
        var averages =
            from average in grades
                .GroupBy(grade => grade.StudentId)
                .Select(byStudent => new { StudentId = byStudent.Key, Value = Math.Round(byStudent.Average(grade => grade.Value), 2) })
            join student in context.Students on average.StudentId equals student.Id
            select new { average.StudentId, student.Name, average.Value };

        var best = await averages
            .OrderByDescending(row => row.Value)
            .ThenBy(row => EF.Functions.Collate(row.Name, Collations.Spanish))
            .ThenBy(row => row.StudentId)
            .Take(ListSize)
            .ToListAsync(cancellationToken);
        var lowest = await averages
            .OrderBy(row => row.Value)
            .ThenBy(row => EF.Functions.Collate(row.Name, Collations.Spanish))
            .ThenBy(row => row.StudentId)
            .Take(ListSize)
            .ToListAsync(cancellationToken);

        var overall = await grades.AverageAsync(grade => (decimal?)grade.Value, cancellationToken);

        return new DashboardSummary(
            await context.Students.CountAsync(cancellationToken),
            await context.Teachers.CountAsync(cancellationToken),
            await grades.CountAsync(cancellationToken),
            overall is { } value ? Math.Round(value, 2, MidpointRounding.AwayFromZero) : null,
            [.. best.Select(row => new StudentAverage(row.StudentId, row.Name, row.Value))],
            [.. lowest.Select(row => new StudentAverage(row.StudentId, row.Name, row.Value))]);
    }
}
