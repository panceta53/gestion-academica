using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Teachers;
using Academic.Domain.Teachers;
using Microsoft.EntityFrameworkCore;

namespace Academic.Infrastructure.Persistence;

internal sealed class TeacherStore(AcademicDbContext context) : PersonStore<Teacher>(context), ITeacherStore
{
    public Task<PagedResult<Person>> ListAsync(ListTeachersQuery query, CancellationToken cancellationToken)
    {
        var teachers = Context.Teachers.AsNoTracking();
        if (query.WithoutUser)
        {
            teachers = teachers.Where(teacher => !Context.Users.Any(user => user.TeacherId == teacher.Id));
        }

        return ListPeopleAsync(teachers, query, cancellationToken);
    }

    public override Task<int> CountGradesAsync(int id, CancellationToken cancellationToken) =>
        Context.Grades.CountAsync(grade => grade.TeacherId == id, cancellationToken);

    public Task<bool> HasUserAsync(int id, CancellationToken cancellationToken) =>
        Context.Users.AnyAsync(user => user.TeacherId == id, cancellationToken);
}
