using FluentValidation;
using Library.Application.DTOs.Members;
using Library.Domain.Constants;

namespace Library.Application.Validators;

public sealed class MemberListQueryValidator : AbstractValidator<MemberListQueryDto>
{
    private static readonly string[] AllowedStatuses =
    [
        DomainConstants.MemberStatuses.Active,
        DomainConstants.MemberStatuses.Suspended,
        DomainConstants.MemberStatuses.Inactive
    ];

    public MemberListQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.MemberCategoryId)
            .GreaterThan(0).When(x => x.MemberCategoryId.HasValue)
            .WithMessage("MemberCategoryId must be greater than 0.");

        RuleFor(x => x.Status)
            .Must(s => AllowedStatuses.Contains(s!.Trim(), StringComparer.Ordinal))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage("Status must be one of: Active, Suspended, Inactive.");
    }
}

public sealed class RegisterMemberRequestValidator : AbstractValidator<RegisterMemberRequestDto>
{
    private static readonly string[] AllowedIdTypes =
    [
        DomainConstants.IdTypes.University,
        DomainConstants.IdTypes.National
    ];

    public RegisterMemberRequestValidator()
    {
        RuleFor(x => x.IdType)
            .NotEmpty().WithMessage("ID type is required.")
            .Must(t => AllowedIdTypes.Contains(t?.Trim(), StringComparer.Ordinal))
            .WithMessage("ID type must be either 'University' or 'National'.");

        RuleFor(x => x.IdNumber)
            .NotEmpty().WithMessage("ID number is required.")
            .MaximumLength(30).WithMessage("ID number must not exceed 30 characters.");

        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(100).WithMessage("Full name must not exceed 100 characters.");

        RuleFor(x => x.MemberCategoryId)
            .GreaterThan(0).WithMessage("A valid MemberCategoryId is required.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(150).WithMessage("Email must not exceed 150 characters.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(20).WithMessage("Phone number must not exceed 20 characters.");
    }
}

public sealed class UpdateMemberRequestValidator : AbstractValidator<UpdateMemberRequestDto>
{
    public UpdateMemberRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(100).WithMessage("Full name must not exceed 100 characters.");

        RuleFor(x => x.MemberCategoryId)
            .GreaterThan(0).WithMessage("A valid MemberCategoryId is required.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(150).WithMessage("Email must not exceed 150 characters.");

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(20).WithMessage("Phone number must not exceed 20 characters.");
    }
}

public sealed class ChangeMemberStatusRequestValidator : AbstractValidator<ChangeMemberStatusRequestDto>
{
    public ChangeMemberStatusRequestValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty().WithMessage("A reason is required for member status changes.")
            .MaximumLength(300).WithMessage("Reason must not exceed 300 characters.");
    }
}
