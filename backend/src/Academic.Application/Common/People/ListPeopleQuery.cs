using Academic.Application.Common.Paging;

namespace Academic.Application.Common.People;

/// <summary>
/// What a list of students or teachers can be asked.
/// </summary>
public abstract record ListPeopleQuery(PageRequest Paging, string? Search, string? SortBy, string? Direction)
    : ListQuery(Paging, Search, SortBy, Direction)
{
    public const string SortByName = "nombre";
    public const string SortById = "id";
}

internal abstract class ListPeopleQueryValidator<TQuery>()
    : ListQueryValidator<TQuery>(ListPeopleQuery.SortByName, ListPeopleQuery.SortById)
    where TQuery : ListPeopleQuery;
