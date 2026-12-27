using Academic.Application;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Common.Results;
using Academic.Application.Students;
using Academic.Domain.Students;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.UnitTests.Students;

[Trait("HU", "BE-EST-01")]
public class StudentHandlerTests
{
    private readonly FakeStudents _students = new();

    [Fact]
    public async Task Creating_stores_the_trimmed_name()
    {
        var result = await SendAsync<CreateStudentCommand, Person>(new CreateStudentCommand("  María Peña "));

        result.Value.ShouldBe(new Person(31, "María Peña"));
        _students.Added.ShouldBe(["María Peña"]);
    }

    [Fact]
    public async Task Updating_stores_the_trimmed_name()
    {
        var result = await SendAsync<UpdateStudentCommand, Person>(new UpdateStudentCommand(2, " Ana Torres "));

        result.Value.ShouldBe(new Person(2, "Ana Torres"));
        _students.Renamed.ShouldBe([(2, "Ana Torres")]);
    }

    [Theory]
    [InlineData(4, "No se puede eliminar: el estudiante tiene 4 notas registradas.")]
    [InlineData(1, "No se puede eliminar: el estudiante tiene 1 nota registrada.")]
    public async Task A_student_with_grades_is_not_deleted(int grades, string message)
    {
        _students.Grades = grades;

        var result = await SendAsync<DeleteStudentCommand, int>(new DeleteStudentCommand(1));

        var error = result.Error.ShouldNotBeNull();
        error.Kind.ShouldBe(ErrorKind.Conflict);
        error.Detail.ShouldBe(message);
        _students.Deletions.ShouldBe(0);
    }

    [Fact]
    public async Task A_grade_created_between_the_count_and_the_deletion_is_a_conflict()
    {
        _students.Outcome = DeleteOutcome.InUse;
        _students.GradesAfterDeletion = 1;

        var result = await SendAsync<DeleteStudentCommand, int>(new DeleteStudentCommand(1));

        var error = result.Error.ShouldNotBeNull();
        error.Kind.ShouldBe(ErrorKind.Conflict);
        error.Detail.ShouldBe("No se puede eliminar: el estudiante tiene 1 nota registrada.");
    }

    private async Task<Result<TResponse>> SendAsync<TCommand, TResponse>(TCommand command)
    {
        await using var services = new ServiceCollection()
            .AddApplication()
            .AddSingleton<IStudentStore>(_students)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>()
            .HandleAsync(command);
    }

    private sealed class FakeStudents : IStudentStore
    {
        public List<string> Added { get; } = [];

        public List<(int Id, string Name)> Renamed { get; } = [];

        public int Grades { get; set; }

        public int? GradesAfterDeletion { get; set; }

        public DeleteOutcome Outcome { get; set; } = DeleteOutcome.Deleted;

        public int Deletions { get; private set; }

        public Task<PagedResult<Person>> ListAsync(ListStudentsQuery query, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Person?> FindAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> AddAsync(Student student, CancellationToken cancellationToken)
        {
            Added.Add(student.Name);
            return Task.FromResult(31);
        }

        public Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken)
        {
            Renamed.Add((id, name));
            return Task.FromResult(true);
        }

        public Task<int> CountGradesAsync(int id, CancellationToken cancellationToken) => Task.FromResult(Grades);

        public Task<DeleteOutcome> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            Deletions++;
            Grades = GradesAfterDeletion ?? Grades;
            return Task.FromResult(Outcome);
        }
    }
}
