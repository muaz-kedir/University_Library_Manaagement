using FluentValidation;
using Library.Application.DTOs.Renewals;
using Library.Domain.Constants;

namespace Library.Application.Validators;

public sealed class RenewalRequestValidator : AbstractValidator<RenewalRequestDto>
{
    public RenewalRequestValidator()
    {
        RuleFor(x => x.LoanItemId).GreaterThan(0);
        RuleFor(x => x.Decision).Must(x => x is DomainConstants.RenewalDecisions.Approved
            or DomainConstants.RenewalDecisions.Rejected)
            .WithMessage("Decision must be Approved or Rejected.");
        RuleFor(x => x.RejectionReason).MaximumLength(200);
        RuleFor(x => x.RejectionReason).NotEmpty()
            .When(x => x.Decision == DomainConstants.RenewalDecisions.Rejected);
        RuleFor(x => x.RejectionReason).Null()
            .When(x => x.Decision == DomainConstants.RenewalDecisions.Approved)
            .WithMessage("RejectionReason must be omitted for an approval request.");
    }
}

public sealed class RenewalHistoryQueryValidator : AbstractValidator<RenewalHistoryQueryDto>
{
    public RenewalHistoryQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
