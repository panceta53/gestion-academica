using Academic.Application.Common.Paging;
using Academic.Domain.Grades;

namespace Academic.Application.Grades;

/// <summary>A grade with the names of its student and its teacher.</summary>
public sealed record GradeDetails(
    int Id, string Name, int TeacherId, string TeacherName, int StudentId, string StudentName, decimal Value);

/// <summary>What happened when a grade was written.</summary>
public enum GradeWrite
{
    Saved,

    /// <summary>The student already has a grade with that name from that teacher (RN-06).</summary>
    Duplicate,

    /// <summary>There is no such grade, or it is not of the owner the write was limited to.</summary>
    NotFound,

    StudentMissing,
    TeacherMissing,
}

public interface IGradeStore
{
    Task<PagedResult<GradeDetails>> ListAsync(ListGradesQuery query, CancellationToken cancellationToken);

    Task<GradeDetails?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>The id is only meaningful when the grade was saved.</summary>
    Task<(GradeWrite Outcome, int Id)> AddAsync(Grade grade, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the stored grade. With an owner, only a grade of that teacher is written, checked in the
    /// same statement.
    /// </summary>
    Task<GradeWrite> UpdateAsync(int id, Grade grade, int? ownerId, CancellationToken cancellationToken);

    /// <summary>Like <see cref="UpdateAsync"/>, limited to the owner when there is one.</summary>
    Task<bool> DeleteAsync(int id, int? ownerId, CancellationToken cancellationToken);
}
