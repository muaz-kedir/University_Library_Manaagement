using FluentValidation;
using Library.Application.DTOs.Returns;
using Library.Domain.Constants;

namespace Library.Application.Validators;

public sealed class ReturnRequestValidator : AbstractValidator<ReturnRequestDto>
{
    public ReturnRequestValidator()
    {
        RuleFor(x => x.LoanItemId).GreaterThan(0);
        RuleFor(x => x.ReturnCondition).Must(x => x is DomainConstants.ReturnConditions.Good
            or DomainConstants.ReturnConditions.Damaged or DomainConstants.ReturnConditions.LostMissing)
            .WithMessage("ReturnCondition must be Good, Damaged or Lost/Missing.");
        RuleFor(x => x.ReturnNote).MaximumLength(300);
        RuleFor(x => x.ReturnNote).NotEmpty().When(x => x.ReturnCondition is
            DomainConstants.ReturnConditions.Damaged or DomainConstants.ReturnConditions.LostMissing);
    }
}

public sealed class OpenReturnQueryValidator : AbstractValidator<OpenReturnQueryDto>
{
    public OpenReturnQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.MemberId).GreaterThan(0).When(x => x.MemberId.HasValue);
        RuleFor(x => x.CopyId).GreaterThan(0).When(x => x.CopyId.HasValue);
        RuleFor(x => x.LoanItemId).GreaterThan(0).When(x => x.LoanItemId.HasValue);
        RuleFor(x => x.IdType).Must(x => x is DomainConstants.IdTypes.University or DomainConstants.IdTypes.National)
            .When(x => !string.IsNullOrWhiteSpace(x.IdType));
        RuleFor(x => x.IdNumber).MaximumLength(30);
        RuleFor(x => x.Barcode).MaximumLength(50);
        RuleFor(x => x.ResourceTitle).MaximumLength(250);
    }
}
