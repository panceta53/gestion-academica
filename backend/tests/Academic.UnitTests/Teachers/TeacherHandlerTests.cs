using Academic.Application;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Common.Results;
using Academic.Application.Teachers;
using Academic.Domain.Teachers;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.UnitTests.Teachers;

[Trait("HU", "BE-PRO-01")]
public class TeacherHandlerTests
{
    private const string Linked = "No se puede eliminar: el profesor está vinculado a un usuario.";
    private const string OneGrade = "No se puede eliminar: el profesor tiene 1 nota registrada.";

    private readonly FakeTeachers _teachers = new();

    [Theory]
    [InlineData(7, true, "No se puede eliminar: el profesor tiene 7 notas registradas.")]
    [InlineData(1, false, OneGrade)]
    [InlineData(0, true, Linked)]
    public async Task A_teacher_in_use_is_not_deleted(int grades, bool linked, string message)
    {
        _teachers.Grades = grades;
        _teachers.Linked = linked;

        var result = await DeleteAsync();

        ShouldBeConflict(result, message);
        _teachers.Deletions.ShouldBe(0);
    }

    [Theory]
    [InlineData(1, false, OneGrade)]
    [InlineData(0, true, Linked)]
    [InlineData(0, false, "No se puede eliminar: el profesor está en uso.")]
    public async Task A_link_made_between_the_checks_and_the_deletion_is_a_conflict(
        int grades, bool linked, string message)
    {
        _teachers.Outcome = DeleteOutcome.InUse;
        _teachers.AfterDeletion = () => (_teachers.Grades, _teachers.Linked) = (grades, linked);

        var result = await DeleteAsync();

        ShouldBeConflict(result, message);
    }

    private static void ShouldBeConflict(Result<int> result, string message)
    {
        var error = result.Error.ShouldNotBeNull();
        error.Kind.ShouldBe(ErrorKind.Conflict);
        error.Detail.ShouldBe(message);
    }

    private async Task<Result<int>> DeleteAsync()
    {
        await using var services = new ServiceCollection()
            .AddApplication()
            .AddSingleton<ITeacherStore>(_teachers)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<DeleteTeacherCommand, int>>()
            .HandleAsync(new DeleteTeacherCommand(1));
    }

    private sealed class FakeTeachers : ITeacherStore
    {
        public int Grades { get; set; }

        public bool Linked { get; set; }

        public Action? AfterDeletion { get; set; }

        public DeleteOutcome Outcome { get; set; } = DeleteOutcome.Deleted;

        public int Deletions { get; private set; }

        public Task<int> CountGradesAsync(int id, CancellationToken cancellationToken) => Task.FromResult(Grades);

        public Task<bool> HasUserAsync(int id, CancellationToken cancellationToken) => Task.FromResult(Linked);

        public Task<DeleteOutcome> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            Deletions++;
            AfterDeletion?.Invoke();
            return Task.FromResult(Outcome);
        }

        public Task<PagedResult<Person>> ListAsync(ListTeachersQuery query, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Person?> FindAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> AddAsync(Teacher person, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
