using Library.Application.DTOs.Loans;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class LoanValidatorsUnitTests
{
    [Fact]
    public void CheckoutRequestValidator_AcceptsValidCopyIdsOrBarcodes()
    {
        var v = new CheckoutRequestValidator();
        Assert.True(v.Validate(new CheckoutRequestDto { MemberId = 1, CopyIds = [10, 20] }).IsValid);
        Assert.True(v.Validate(new CheckoutRequestDto { MemberId = 1, Barcodes = ["BC-1", "BC-2"] }).IsValid);
        Assert.True(v.Validate(new CheckoutRequestDto { MemberId = 1, CopyIds = [10], Barcodes = ["BC-2"] }).IsValid);
    }

    [Fact]
    public void CheckoutRequestValidator_RejectsInvalidRequests()
    {
        var v = new CheckoutRequestValidator();
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 0, CopyIds = [1] }).IsValid);
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 1 }).IsValid);
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 1, CopyIds = [], Barcodes = [] }).IsValid);
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 1, CopyIds = [5, 5] }).IsValid);
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 1, CopyIds = [0] }).IsValid);
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 1, Barcodes = ["BC-1", "BC-1"] }).IsValid);
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 1, Barcodes = ["  "] }).IsValid);
        Assert.False(v.Validate(new CheckoutRequestDto { MemberId = 1, Barcodes = [new string('B', 51)] }).IsValid);
    }

    [Theory]
    [InlineData(1, 10, null, true)]
    [InlineData(1, 10, 5, true)]
    [InlineData(0, 10, null, false)]
    [InlineData(1, 0, null, false)]
    [InlineData(1, 101, null, false)]
    [InlineData(1, 10, 0, false)]
    public void LoanListQueryValidator_ValidatesParameters(int page, int pageSize, int? memberId, bool expectedValid)
    {
        var v = new LoanListQueryValidator();
        Assert.Equal(expectedValid, v.Validate(new LoanListQueryDto { Page = page, PageSize = pageSize, MemberId = memberId }).IsValid);
    }
}
