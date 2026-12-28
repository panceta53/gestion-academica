using Academic.Domain.Common;

namespace Academic.Domain.Teachers;

public sealed class Teacher : RegisteredPerson
{
    private Teacher()
    {
    }

    public Teacher(string name)
        : base(name)
    {
    }
}
