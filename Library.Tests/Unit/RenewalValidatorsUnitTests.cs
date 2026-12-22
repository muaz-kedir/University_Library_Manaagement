using Library.Application.DTOs.Renewals;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class RenewalValidatorsUnitTests
{
    [Theory]
    [InlineData(1, "Approved", null, true)]
    [InlineData(1, "Rejected", "Staff declined request", true)]
    [InlineData(0, "Approved", null, false)]
    [InlineData(-1, "Approved", null, false)]
    [InlineData(1, "Pending", null, false)]
    [InlineData(1, "Rejected", null, false)]
    [InlineData(1, "Rejected", "  ", false)]
    [InlineData(1, "Approved", "Reason", false)]
    public void ValidatesDecision(int item, string decision, string? reason, bool expected)
    {
        Assert.Equal(expected, new RenewalRequestValidator().Validate(new RenewalRequestDto
        { LoanItemId = item, Decision = decision, RejectionReason = reason }).IsValid);
    }

    [Fact]
    public void RejectionReasonRespectsDatabaseLimit()
    {
        var validator = new RenewalRequestValidator();
        var request = new RenewalRequestDto { LoanItemId = 1, Decision = "Rejected", RejectionReason = new string('x', 200) };
        Assert.True(validator.Validate(request).IsValid);
        Assert.False(validator.Validate(request with { RejectionReason = new string('x', 201) }).IsValid);
    }

    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(0, 10, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    public void ValidatesHistoryPagination(int page, int size, bool expected)
        => Assert.Equal(expected, new RenewalHistoryQueryValidator().Validate(new RenewalHistoryQueryDto
        { Page = page, PageSize = size }).IsValid);
}
