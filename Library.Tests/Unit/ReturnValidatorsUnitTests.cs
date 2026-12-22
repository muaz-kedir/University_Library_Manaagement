using Library.Application.DTOs.Returns;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class ReturnValidatorsUnitTests
{
    [Theory]
    [InlineData(1, "Good", null, true)]
    [InlineData(1, "Good", "Checked", true)]
    [InlineData(1, "Damaged", "Torn cover", true)]
    [InlineData(1, "Lost/Missing", "Reported missing", true)]
    [InlineData(0, "Good", null, false)]
    [InlineData(-1, "Good", null, false)]
    [InlineData(1, null, null, false)]
    [InlineData(1, "", null, false)]
    [InlineData(1, "Lost", "Note", false)]
    [InlineData(1, "Available", null, false)]
    [InlineData(1, "Borrowed", null, false)]
    [InlineData(1, "Damaged", null, false)]
    [InlineData(1, "Lost/Missing", null, false)]
    [InlineData(1, "Damaged", "  ", false)]
    [InlineData(1, "Lost/Missing", "\t", false)]
    public void ValidatesConditions(int id, string? condition, string? note, bool valid)
        => Assert.Equal(valid, new ReturnRequestValidator().Validate(new ReturnRequestDto
        { LoanItemId = id, ReturnCondition = condition!, ReturnNote = note }).IsValid);

    [Fact]
    public void NoteLengthMatchesSchema()
    {
        var validator = new ReturnRequestValidator();
        var request = new ReturnRequestDto { LoanItemId = 1, ReturnCondition = "Damaged", ReturnNote = new string('x', 300) };
        Assert.True(validator.Validate(request).IsValid);
        Assert.False(validator.Validate(request with { ReturnNote = new string('x', 301) }).IsValid);
    }

    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(0, 10, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    public void ValidatesPagination(int page, int size, bool valid)
        => Assert.Equal(valid, new OpenReturnQueryValidator().Validate(new OpenReturnQueryDto
        { Page = page, PageSize = size }).IsValid);

    [Fact]
    public void ValidatesLookupIdsAndType()
    {
        var validator = new OpenReturnQueryValidator();
        Assert.True(validator.Validate(new OpenReturnQueryDto { MemberId = 1, CopyId = 2, LoanItemId = 3, IdType = "University" }).IsValid);
        Assert.True(validator.Validate(new OpenReturnQueryDto { IdType = "" }).IsValid);
        Assert.True(validator.Validate(new OpenReturnQueryDto { IdType = "   " }).IsValid);
        Assert.False(validator.Validate(new OpenReturnQueryDto { MemberId = 0, CopyId = -1, LoanItemId = 0, IdType = "Other" }).IsValid);
    }
}
