using Academic.Application.Auth;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Results;
using Academic.Application.Grades;

namespace Academic.Application.Dashboard;

public sealed record GetDashboardQuery;

public sealed record StudentAverage(int StudentId, string Name, decimal Average);

/// <summary>The average is <see langword="null"/> when there are no grades.</summary>
public sealed record DashboardSummary(
    int TotalStudents,
    int TotalTeachers,
    int TotalGrades,
    decimal? OverallAverage,
    IReadOnlyList<StudentAverage> Best,
    IReadOnlyList<StudentAverage> Lowest);

public interface IDashboardStore
{
    /// <summary>With an owner, the grade figures and both lists count only the grades of that teacher.</summary>
    Task<DashboardSummary> SummarizeAsync(int? ownerId, CancellationToken cancellationToken);
}

public sealed class GetDashboardHandler(IDashboardStore dashboard, ICurrentUser user)
    : IQueryHandler<GetDashboardQuery, DashboardSummary>
{
    public async Task<Result<DashboardSummary>> HandleAsync(
        GetDashboardQuery query, CancellationToken cancellationToken = default) =>
        await dashboard.SummarizeAsync(user.OwnerScope(), cancellationToken);
}
