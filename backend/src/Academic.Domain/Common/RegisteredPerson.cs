namespace Academic.Domain.Common;

/// <summary>
/// Someone the school keeps by name: a student or a teacher.
/// </summary>
public abstract class RegisteredPerson
{
    // For the persistence layer, which reads stored people as they are.
    protected RegisteredPerson()
    {
    }

    protected RegisteredPerson(string name) => Name = PersonName.From(name);

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;
}
