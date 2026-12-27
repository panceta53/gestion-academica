using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Domain.Students;

namespace Academic.Application.Students;

public interface IStudentStore
{
    Task<PagedResult<Person>> ListAsync(ListStudentsQuery query, CancellationToken cancellationToken);

    Task<Person?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>Stores a new student and answers its id.</summary>
    Task<int> AddAsync(Student student, CancellationToken cancellationToken);

    /// <summary>Answers <see langword="false"/> when the student does not exist.</summary>
    Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken);

    Task<int> CountGradesAsync(int id, CancellationToken cancellationToken);

    Task<DeleteOutcome> DeleteAsync(int id, CancellationToken cancellationToken);
}

public enum DeleteOutcome
{
    Deleted,
    NotFound,

    /// <summary>The database still has records that point to it.</summary>
    InUse,
}
