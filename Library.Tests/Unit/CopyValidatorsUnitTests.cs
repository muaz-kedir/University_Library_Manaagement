using Library.Application.DTOs.Copies;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class CopyValidatorsUnitTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData("BC-000123", true)]
    public void CopyValidators_AcceptOptionalBarcode(string? barcode, bool expectedValid)
    {
        Assert.Equal(expectedValid, new CreateCopyRequestValidator().Validate(new CreateCopyRequestDto { Barcode = barcode }).IsValid);
        Assert.Equal(expectedValid, new UpdateCopyRequestValidator().Validate(new UpdateCopyRequestDto { Barcode = barcode }).IsValid);
    }

    [Fact]
    public void CopyValidators_EnforceMaxLengths()
    {
        var create = new CreateCopyRequestValidator();
        var update = new UpdateCopyRequestValidator();

        Assert.True(create.Validate(new CreateCopyRequestDto { Barcode = new string('B', 50), Notes = new string('N', 300) }).IsValid);
        Assert.False(create.Validate(new CreateCopyRequestDto { Barcode = new string('B', 51) }).IsValid);
        Assert.False(create.Validate(new CreateCopyRequestDto { Notes = new string('N', 301) }).IsValid);

        Assert.True(update.Validate(new UpdateCopyRequestDto { Barcode = new string('B', 50), Notes = new string('N', 300) }).IsValid);
        Assert.False(update.Validate(new UpdateCopyRequestDto { Barcode = new string('B', 51) }).IsValid);
        Assert.False(update.Validate(new UpdateCopyRequestDto { Notes = new string('N', 301) }).IsValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("Available", true)]
    [InlineData("Borrowed", true)]
    [InlineData("Reserved", true)]
    [InlineData("Damaged", true)]
    [InlineData("Lost", true)]
    [InlineData("Archived", true)]
    [InlineData("available", false)]
    [InlineData("Missing", false)]
    public void CopyListQueryValidator_ValidatesApprovedStatuses(string? status, bool expectedValid)
    {
        var validator = new CopyListQueryValidator();
        var result = validator.Validate(new CopyListQueryDto { Status = status, Page = 1, PageSize = 10 });
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Theory]
    [InlineData(0, 10, null, false)]
    [InlineData(1, 0, null, false)]
    [InlineData(1, 101, null, false)]
    [InlineData(1, 10, 0, false)]
    [InlineData(1, 10, 5, true)]
    public void CopyListQueryValidator_ValidatesPagingAndResourceId(int page, int pageSize, int? resourceId, bool expectedValid)
    {
        var validator = new CopyListQueryValidator();
        var result = validator.Validate(new CopyListQueryDto { Page = page, PageSize = pageSize, ResourceId = resourceId });
        Assert.Equal(expectedValid, result.IsValid);
    }
}
