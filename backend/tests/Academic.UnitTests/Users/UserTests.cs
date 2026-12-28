using Academic.Domain.Users;
using Shouldly;

namespace Academic.UnitTests.Users;

[Trait("HU", "BE-USU-01")]
public class UserTests
{
    // RN-15
    [Theory]
    [InlineData(UserRole.Teacher, 1, true)]
    [InlineData(UserRole.Teacher, null, false)]
    [InlineData(UserRole.Administrator, null, true)]
    [InlineData(UserRole.Administrator, 1, false)]
    public void Only_a_teacher_account_is_linked_to_a_teacher(UserRole role, int? teacherId, bool valid)
    {
        User.HasValidTeacherLink(role, teacherId).ShouldBe(valid);

        var create = () => new User("ana@colegio.edu.co", "hash", role, teacherId);

        if (valid)
        {
            create().TeacherId.ShouldBe(teacherId);
        }
        else
        {
            Should.Throw<ArgumentException>(create);
        }
    }

    // RN-13: the email is unique whatever its case.
    [Fact]
    public void The_email_is_kept_in_lower_case_without_surrounding_spaces()
    {
        var user = new User("  Ana@Colegio.EDU.co ", "hash", UserRole.Administrator, null);

        user.Email.ShouldBe("ana@colegio.edu.co");
        user.IsActive.ShouldBeTrue();
    }
}
