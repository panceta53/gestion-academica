using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Domain.Teachers;

namespace Academic.Application.Teachers;

public interface ITeacherStore : IPersonStore<Teacher>
{
    Task<PagedResult<Person>> ListAsync(ListTeachersQuery query, CancellationToken cancellationToken);

    /// <summary>Whether an account, active or not, belongs to the teacher.</summary>
    Task<bool> HasUserAsync(int id, CancellationToken cancellationToken);
}
