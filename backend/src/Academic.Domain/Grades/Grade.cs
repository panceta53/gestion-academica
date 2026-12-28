namespace Academic.Domain.Grades;

/// <summary>
/// A grade with its name (RN-02) and its value (RN-03), given by a teacher to a student.
/// </summary>
public sealed class Grade
{
    public const int MinimumNameLength = 3;
    public const int MaximumNameLength = 100;
    public const int ValueDecimals = 2;
    public const decimal MinimumValue = 0m;
    public const decimal MaximumValue = 5m;

    // For the persistence layer, which reads stored grades as they are.
    private Grade()
    {
    }

    public Grade(string name, int teacherId, int studentId, decimal value)
    {
        Name = HasValidName(name)
            ? name.Trim()
            : throw new ArgumentException(
                $"A grade name has from {MinimumNameLength} to {MaximumNameLength} characters.", nameof(name));
        Value = HasValidValue(value)
            ? value
            : throw new ArgumentException(
                $"A grade goes from {MinimumValue} to {MaximumValue} with {ValueDecimals} decimals.", nameof(value));
        TeacherId = teacherId;
        StudentId = studentId;
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int TeacherId { get; private set; }

    public int StudentId { get; private set; }

    public decimal Value { get; private set; }

    public static bool HasValidName(string? name) =>
        name?.Trim().Length is >= MinimumNameLength and <= MaximumNameLength;

    public static bool HasValidValue(decimal value) =>
        value is >= MinimumValue and <= MaximumValue && decimal.Round(value, ValueDecimals) == value;
}
