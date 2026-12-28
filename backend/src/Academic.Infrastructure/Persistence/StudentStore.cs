using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Students;
using Academic.Domain.Students;
using Microsoft.EntityFrameworkCore;

namespace Academic.Infrastructure.Persistence;

internal sealed class StudentStore(AcademicDbContext context) : PersonStore<Student>(context), IStudentStore
{
    public Task<PagedResult<Person>> ListAsync(ListStudentsQuery query, CancellationToken cancellationToken) =>
        ListPeopleAsync(Context.Students.AsNoTracking(), query, cancellationToken);

    public override Task<int> CountGradesAsync(int id, CancellationToken cancellationToken) =>
        Context.Grades.CountAsync(grade => grade.StudentId == id, cancellationToken);
}
