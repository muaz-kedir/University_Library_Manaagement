using Library.Application.DTOs.Reservations;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class ReservationValidatorsUnitTests
{
    [Theory]
    [InlineData(1, 1, true)]
    [InlineData(0, 1, false)]
    [InlineData(1, 0, false)]
    public void ValidatesCreateIds(int memberId, int resourceId, bool valid)
        => Assert.Equal(valid, new CreateReservationRequestValidator().Validate(new CreateReservationRequestDto
        { MemberId = memberId, ResourceId = resourceId }).IsValid);

    [Theory]
    [InlineData("Desk cancelled", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void ValidatesCancellationReason(string reason, bool valid)
        => Assert.Equal(valid, new CancelReservationRequestValidator().Validate(new CancelReservationRequestDto { Reason = reason }).IsValid);

    [Fact]
    public void CancellationReasonMatchesSchemaLimit()
    {
        var validator = new CancelReservationRequestValidator();
        Assert.True(validator.Validate(new CancelReservationRequestDto { Reason = new string('x', 200) }).IsValid);
        Assert.False(validator.Validate(new CancelReservationRequestDto { Reason = new string('x', 201) }).IsValid);
    }

    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(0, 10, false)]
    [InlineData(1, 101, false)]
    public void ValidatesPagination(int page, int pageSize, bool valid)
        => Assert.Equal(valid, new ReservationListQueryValidator().Validate(new ReservationListQueryDto { Page = page, PageSize = pageSize }).IsValid);
}
