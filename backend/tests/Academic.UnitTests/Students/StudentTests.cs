using Academic.Domain.Students;
using Shouldly;

namespace Academic.UnitTests.Students;

// RN-01
[Trait("HU", "BE-EST-01")]
public class StudentTests
{
    [Theory]
    [InlineData("  María Peña  ", "María Peña")]
    [InlineData("Eva", "Eva")]
    public void A_student_keeps_the_name_without_surrounding_spaces(string given, string kept) =>
        new Student(given).Name.ShouldBe(kept);

    [Theory]
    [InlineData("")]
    [InlineData("  Ma  ")]
    public void A_student_cannot_have_a_short_name(string name) =>
        Should.Throw<ArgumentException>(() => new Student(name));

    [Fact]
    public void A_student_cannot_have_a_name_over_100_characters() =>
        Should.Throw<ArgumentException>(() => new Student(new string('a', 101)));
}
