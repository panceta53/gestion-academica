using Academic.Application.Common.Paging;
using Shouldly;

namespace Academic.UnitTests.Paging;

[Trait("HU", "BE-BASE-01")]
public class PageRequestValidatorTests
{
    private readonly PageRequestValidator _validator = new();

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(50)]
    public void Accepts_allowed_page_sizes(int pageSize) =>
        _validator.Validate(new PageRequest(1, pageSize)).IsValid.ShouldBeTrue();

    // Scenario 1 @RN-11
    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(1000)]
    public void Rejects_other_page_sizes(int pageSize)
    {
        var result = _validator.Validate(new PageRequest(1, pageSize));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("El tamaño de página debe ser 10, 25 o 50.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_pages_below_one(int page)
    {
        var result = _validator.Validate(new PageRequest(page, 10));

        result.Errors.ShouldHaveSingleItem().ErrorMessage.ShouldBe("La página debe ser mayor o igual a 1.");
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    public void Computes_total_pages(int totalItems, int expected) =>
        new PagedResult<int>([], 1, 10, totalItems).TotalPages.ShouldBe(expected);
}
