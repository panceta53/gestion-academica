using Academic.Domain.Common;

namespace Academic.Application.Common.People;

/// <summary>
/// What students and teachers are stored with.
/// </summary>
public interface IPersonStore<in TPerson>
    where TPerson : RegisteredPerson
{
    Task<Person?> FindAsync(int id, CancellationToken cancellationToken);

    /// <summary>Stores a new person and answers its id.</summary>
    Task<int> AddAsync(TPerson person, CancellationToken cancellationToken);

    /// <summary>Answers <see langword="false"/> when the person does not exist.</summary>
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
