using FluentValidation;
using Library.Application.DTOs.Reservations;
using Library.Domain.Constants;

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
        RuleFor(x => x.Reason)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Reason is required.")
            .Must(x => !string.IsNullOrWhiteSpace(x)).WithMessage("Reason is required.")
            .MaximumLength(200).WithMessage("Reason must be at most 200 characters.")
            .Must(x => x == x.Trim()).WithMessage("Reason cannot have surrounding whitespace.");
    }
}

public sealed class ReservationListQueryValidator : AbstractValidator<ReservationListQueryDto>
{
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal)
    {
        DomainConstants.ReservationStatuses.Waiting,
        DomainConstants.ReservationStatuses.Allocated,
        DomainConstants.ReservationStatuses.Collected,
        DomainConstants.ReservationStatuses.Expired,
        DomainConstants.ReservationStatuses.Cancelled
    };

    public ReservationListQueryValidator()
    {
        RuleFor(x => x.MemberId).GreaterThan(0).When(x => x.MemberId.HasValue);
        RuleFor(x => x.ResourceId).GreaterThan(0).When(x => x.ResourceId.HasValue);
        RuleFor(x => x.Status)
            .Must(x => string.IsNullOrWhiteSpace(x) || ValidStatuses.Contains(x.Trim()))
            .WithMessage("Status is invalid.");
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
