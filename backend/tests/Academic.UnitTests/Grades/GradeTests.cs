using System.Globalization;
using Academic.Domain.Grades;
using Shouldly;

namespace Academic.UnitTests.Grades;

[Trait("HU", "BE-NOT-02")]
public class GradeTests
{
    [Fact]
    public void A_grade_keeps_its_name_without_the_surrounding_spaces()
    {
        var grade = new Grade("  Parcial 1 ", teacherId: 1, studentId: 2, value: 4.5m);

        (grade.Name, grade.TeacherId, grade.StudentId, grade.Value).ShouldBe(("Parcial 1", 1, 2, 4.5m));
    }

    [Theory]
    [InlineData("P1", "4.00")]
    [InlineData("Parcial 1", "5.01")]
    [InlineData("Parcial 1", "-0.01")]
    [InlineData("Parcial 1", "3.999")]
    public void A_grade_that_breaks_a_rule_cannot_exist(string name, string value)
    {
        Should.Throw<ArgumentException>(
            () => new Grade(name, 1, 1, decimal.Parse(value, CultureInfo.InvariantCulture)));
    }
}
