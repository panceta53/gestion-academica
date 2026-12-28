using Academic.Domain.Common;

namespace Academic.Domain.Students;

public sealed class Student : RegisteredPerson
{
    private Student()
    {
    }

    public Student(string name)
        : base(name)
    {
    }
}
