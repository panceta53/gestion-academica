using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Domain.Students;

namespace Academic.Application.Students;

public interface IStudentStore : IPersonStore<Student>
{
    Task<PagedResult<Person>> ListAsync(ListStudentsQuery query, CancellationToken cancellationToken);
}
