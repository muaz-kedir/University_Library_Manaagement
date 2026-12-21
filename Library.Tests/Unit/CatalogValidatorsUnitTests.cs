using Library.Application.DTOs.Authors;
using Library.Application.DTOs.Public;
using Library.Application.DTOs.Resources;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class CatalogValidatorsUnitTests
{
    [Theory]
    [InlineData("Chinua Achebe", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void AuthorValidators_RequireNonEmptyName(string name, bool expectedValid)
    {
        Assert.Equal(expectedValid, new CreateAuthorRequestValidator().Validate(new CreateAuthorRequestDto { FullName = name }).IsValid);
        Assert.Equal(expectedValid, new UpdateAuthorRequestValidator().Validate(new UpdateAuthorRequestDto { FullName = name }).IsValid);
    }

    [Fact]
    public void AuthorValidators_EnforceMaxLength150()
    {
        var v = new CreateAuthorRequestValidator();
        Assert.True(v.Validate(new CreateAuthorRequestDto { FullName = new string('A', 150) }).IsValid);
        Assert.False(v.Validate(new CreateAuthorRequestDto { FullName = new string('A', 151) }).IsValid);
    }

    [Theory]
    [InlineData(1000, true)]
    [InlineData(2026, true)]
    [InlineData(9999, true)]
    [InlineData(999, false)]
    [InlineData(10000, false)]
    public void ResourceValidators_EnforcePublicationYearRange(int year, bool expectedValid)
    {
        var create = new CreateResourceRequestDto
        {
            Title = "Algorithms",
            ResourceTypeId = 1,
            SubjectCategoryId = 1,
            PublicationYear = year
        };
        var update = new UpdateResourceRequestDto
        {
            Title = "Algorithms",
            ResourceTypeId = 1,
            SubjectCategoryId = 1,
            PublicationYear = year
        };

        Assert.Equal(expectedValid, new CreateResourceRequestValidator().Validate(create).IsValid);
        Assert.Equal(expectedValid, new UpdateResourceRequestValidator().Validate(update).IsValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("978-0-13-468599-1", true)]
    [InlineData("0134685997", true)]
    [InlineData("013468599X", true)]
    [InlineData("1234-5678", true)]
    [InlineData("1234-567X", true)]
    [InlineData("not-an-isbn", false)]
    [InlineData("12345", false)]
    public void ResourceValidators_ValidateIsbnIssnFormat(string? isbnIssn, bool expectedValid)
    {
        var dto = new CreateResourceRequestDto
        {
            Title = "Effective Java",
            ResourceTypeId = 1,
            SubjectCategoryId = 1,
            PublicationYear = 2018,
            IsbnIssn = isbnIssn
        };
        Assert.Equal(expectedValid, new CreateResourceRequestValidator().Validate(dto).IsValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("/covers/book.jpg", true)]
    [InlineData("/covers/book.JPEG", true)]
    [InlineData("/covers/book.png", true)]
    [InlineData("/covers/book.gif", false)]
    [InlineData("/covers/book.pdf", false)]
    public void ResourceValidators_ValidateCoverImageExtension(string? path, bool expectedValid)
    {
        var dto = new CreateResourceRequestDto
        {
            Title = "Clean Code",
            ResourceTypeId = 1,
            SubjectCategoryId = 1,
            PublicationYear = 2008,
            CoverImagePath = path
        };
        Assert.Equal(expectedValid, new CreateResourceRequestValidator().Validate(dto).IsValid);
    }

    [Fact]
    public void ResourceAuthorValidators_RejectDuplicatesInvalidIdsAndOver255()
    {
        var replace = new ReplaceResourceAuthorsRequestValidator();
        Assert.True(replace.Validate(new ReplaceResourceAuthorsRequestDto { AuthorIds = [] }).IsValid);
        Assert.True(replace.Validate(new ReplaceResourceAuthorsRequestDto { AuthorIds = [1, 2, 3] }).IsValid);
        Assert.False(replace.Validate(new ReplaceResourceAuthorsRequestDto { AuthorIds = [1, 1] }).IsValid);
        Assert.False(replace.Validate(new ReplaceResourceAuthorsRequestDto { AuthorIds = [0, 1] }).IsValid);
        Assert.False(replace.Validate(new ReplaceResourceAuthorsRequestDto { AuthorIds = Enumerable.Range(1, 256).ToList() }).IsValid);

        var add = new AddResourceAuthorRequestValidator();
        Assert.False(add.Validate(new AddResourceAuthorRequestDto { AuthorId = 0 }).IsValid);
        Assert.True(add.Validate(new AddResourceAuthorRequestDto { AuthorId = 5, AuthorOrder = 1 }).IsValid);
    }

    [Fact]
    public void QueryValidators_ValidatePagingAndStatus()
    {
        var pub = new PublicCatalogQueryValidator();
        Assert.True(pub.Validate(new PublicCatalogQueryDto { Page = 1, PageSize = 10 }).IsValid);
        Assert.False(pub.Validate(new PublicCatalogQueryDto { Page = 0, PageSize = 10 }).IsValid);
        Assert.False(pub.Validate(new PublicCatalogQueryDto { Page = 1, PageSize = 101 }).IsValid);

        var staff = new ResourceListQueryValidator();
        Assert.True(staff.Validate(new ResourceListQueryDto { Status = "Active" }).IsValid);
        Assert.True(staff.Validate(new ResourceListQueryDto { Status = "Archived" }).IsValid);
        Assert.False(staff.Validate(new ResourceListQueryDto { Status = "Deleted" }).IsValid);
    }
}
