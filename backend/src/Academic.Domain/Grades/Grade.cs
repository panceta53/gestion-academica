namespace Academic.Domain.Grades;

public sealed class Grade
{
    public const decimal MinimumValue = 0m;
    public const decimal MaximumValue = 5m;

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int TeacherId { get; private set; }

    public int StudentId { get; private set; }

    public decimal Value { get; private set; }
}
