using FluentValidation;
using Library.Application.DTOs.Reservations;

namespace Library.Application.Validators;

public sealed class CreateReservationRequestValidator : AbstractValidator<CreateReservationRequestDto>
{
    public CreateReservationRequestValidator()
    {
        RuleFor(x => x.MemberId).GreaterThan(0);
        RuleFor(x => x.ResourceId).GreaterThan(0);
    }
}

public sealed class CancelReservationRequestValidator : AbstractValidator<CancelReservationRequestDto>
{
    public CancelReservationRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(200).Must(x => x == x.Trim())
            .WithMessage("Reason is required, must be at most 200 characters, and cannot have surrounding whitespace.");
    }
}

public sealed class ReservationListQueryValidator : AbstractValidator<ReservationListQueryDto>
{
    public ReservationListQueryValidator()
    {
        RuleFor(x => x.MemberId).GreaterThan(0).When(x => x.MemberId.HasValue);
        RuleFor(x => x.ResourceId).GreaterThan(0).When(x => x.ResourceId.HasValue);
        RuleFor(x => x.Status).Must(x => x is null || new[] { "Waiting", "Allocated", "Collected", "Expired", "Cancelled" }.Contains(x))
            .WithMessage("Status is invalid.");
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
