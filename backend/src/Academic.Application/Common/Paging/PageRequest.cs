namespace Academic.Application.Common.Paging;

public sealed record PageRequest(int Page = 1, int PageSize = PageRequest.DefaultPageSize)
{
    public const int DefaultPageSize = 10;

    public static IReadOnlyList<int> AllowedPageSizes { get; } = [DefaultPageSize, 25, 50];
}
