using Academic.Application;
using Academic.Application.Auth;
using Academic.Application.Common.Handlers;
using Academic.Application.Common.Paging;
using Academic.Application.Common.People;
using Academic.Application.Common.Results;
using Academic.Application.Grades;
using Academic.Application.Students;
using Academic.Application.Teachers;
using Academic.Domain.Grades;
using Academic.Domain.Users;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Academic.UnitTests.Grades;

/// <summary>
/// What the API tests cannot provoke: things that change between a check and the write.
/// </summary>
[Trait("HU", "BE-NOT-02")]
public class GradeHandlerTests
{
    private const int Own = 1;
    private const int Other = 2;

    private readonly FakeGrades _grades = new();
    private readonly User _user = new() { Role = UserRole.Teacher, TeacherId = Own };

    // Reassigned by an administrator after the ownership was checked: the write must not go through.
    [Fact]
    public async Task A_grade_reassigned_while_being_edited_is_forbidden()
    {
        _grades.BeforeWrite = () => _grades.Owner = Other;

        var result = await SendAsync<UpdateGradeCommand, GradeDetails>(
            new UpdateGradeCommand(7, "Parcial 1", 1, null, 3m));

        result.Error.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.Forbidden);
    }

    [Fact]
    public async Task A_grade_reassigned_while_being_deleted_is_forbidden()
    {
        _grades.BeforeWrite = () => _grades.Owner = Other;

        var result = await SendAsync<DeleteGradeCommand, int>(new DeleteGradeCommand(7));

        result.Error.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.Forbidden);
    }

    // A student deleted after the validation is stopped by the foreign key.
    [Theory]
    [InlineData(GradeWrite.StudentMissing, "idEstudiante", "Seleccione un estudiante.")]
    [InlineData(GradeWrite.TeacherMissing, "idProfesor", "Seleccione un profesor.")]
    public async Task A_reference_lost_before_saving_is_reported_on_its_field(
        GradeWrite outcome, string field, string message)
    {
        _grades.Outcome = outcome;

        var result = await SendAsync<CreateGradeCommand, GradeDetails>(
            new CreateGradeCommand("Parcial 1", 1, null, 3m));

        var error = result.Error.ShouldNotBeNull();
        error.Kind.ShouldBe(ErrorKind.Validation);
        error.Fields[field].ShouldBe([message]);
    }

    // The database forbids it; if it ever happened, nothing is shown or written.
    [Fact]
    public async Task A_teacher_account_without_a_teacher_can_do_nothing()
    {
        _user.TeacherId = null;

        var created = await SendAsync<CreateGradeCommand, GradeDetails>(
            new CreateGradeCommand("Parcial 1", 1, null, 3m));
        var deleted = await SendAsync<DeleteGradeCommand, int>(new DeleteGradeCommand(7));

        created.Error.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.Forbidden);
        deleted.Error.ShouldNotBeNull().Kind.ShouldBe(ErrorKind.Forbidden);
        _grades.Writes.ShouldBe(0);
    }

    private async Task<Result<TResponse>> SendAsync<TCommand, TResponse>(TCommand command)
    {
        await using var services = new ServiceCollection()
            .AddApplication()
            .AddSingleton<IGradeStore>(_grades)
            .AddSingleton<IStudentStore>(new FakeStudents())
            .AddSingleton<ITeacherStore>(new FakeTeachers())
            .AddSingleton<ICurrentUser>(_user)
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>()
            .HandleAsync(command);
    }

    private sealed class User : ICurrentUser
    {
        public int Id => 1;

        public UserRole Role { get; set; }

        public int? TeacherId { get; set; }
    }

    private sealed class FakeGrades : IGradeStore
    {
        public int Owner { get; set; } = Own;

        public GradeWrite Outcome { get; set; } = GradeWrite.Saved;

        public Action? BeforeWrite { get; set; }

        public int Writes { get; private set; }

        public Task<PagedResult<GradeDetails>> ListAsync(ListGradesQuery query, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<GradeDetails?> FindAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult<GradeDetails?>(new GradeDetails(id, "Parcial 1", Owner, "Ana", 1, "Carlos", 4m));

        public Task<(GradeWrite Outcome, int Id)> AddAsync(Grade grade, CancellationToken cancellationToken)
        {
            Writes++;
            return Task.FromResult((Outcome, 7));
        }

        public Task<GradeWrite> UpdateAsync(int id, Grade grade, int? ownerId, CancellationToken cancellationToken)
        {
            BeforeWrite?.Invoke();
            if (ownerId is { } owner && owner != Owner)
            {
                return Task.FromResult(GradeWrite.NotFound);
            }

            Writes++;
            return Task.FromResult(Outcome);
        }

        public Task<bool> DeleteAsync(int id, int? ownerId, CancellationToken cancellationToken)
        {
            BeforeWrite?.Invoke();
            if (ownerId is { } owner && owner != Owner)
            {
                return Task.FromResult(false);
            }

            Writes++;
            return Task.FromResult(true);
        }
    }

    private abstract class FakePeople<TPerson> : IPersonStore<TPerson>
        where TPerson : Academic.Domain.Common.RegisteredPerson
    {
        public Task<Person?> FindAsync(int id, CancellationToken cancellationToken) =>
            Task.FromResult<Person?>(new Person(id, "Alguien"));

        public Task<int> AddAsync(TPerson person, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> RenameAsync(int id, string name, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> CountGradesAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<DeleteOutcome> DeleteAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeStudents : FakePeople<Academic.Domain.Students.Student>, IStudentStore
    {
        public Task<PagedResult<Person>> ListAsync(ListStudentsQuery query, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeTeachers : FakePeople<Academic.Domain.Teachers.Teacher>, ITeacherStore
    {
        public Task<PagedResult<Person>> ListAsync(ListTeachersQuery query, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> HasUserAsync(int id, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
