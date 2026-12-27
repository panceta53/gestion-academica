using Academic.Domain.Common;

namespace Academic.Domain.Students;

public sealed class Student
{
    // For the persistence layer, which reads stored students as they are.
    private Student()
    {
    }

    public Student(string name) => Name = PersonName.From(name);

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
