using Academic.Application.Common.Paging;
using Academic.Infrastructure.Persistence;
using Shouldly;
using Microsoft.EntityFrameworkCore;

namespace Academic.IntegrationTests.Persistence;

[Collection(DatabaseCollection.Name)]
[Trait("HU", "BE-BASE-01")]
public class PagingTests(DatabaseFixture database)
{
    [Theory]
    [InlineData(1, 1, 10)]
    [InlineData(3, 21, 5)]
    [InlineData(4, 0, 0)]
    public async Task Returns_the_requested_slice_and_the_total(int page, int first, int count)
    {
        await using var context = database.CreateContext();
        var query = context.Database
            .SqlQueryRaw<int>("SELECT generate_series(1, 25) AS \"Value\"")
            .OrderBy(value => value);

        var result = await query.ToPagedResultAsync(new PageRequest(page, 10));

        result.TotalItems.ShouldBe(25);
        result.Items.Count.ShouldBe(count);
        result.Items.FirstOrDefault().ShouldBe(first);
    }
}
