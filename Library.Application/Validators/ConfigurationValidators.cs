using FluentValidation;
using Library.Application.DTOs.Configuration;
using Library.Domain.Constants;

namespace Library.Application.Validators;

public sealed class UpdateLibrarySettingsRequestValidator : AbstractValidator<UpdateLibrarySettingsRequestDto>
{
    public UpdateLibrarySettingsRequestValidator()
    {
        RuleFor(x => x.CollectionPeriodHours)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Collection period must be at least 1 hour.");
    }
}

public sealed class CreateResourceTypeRequestValidator : AbstractValidator<CreateResourceTypeRequestDto>
{
    public CreateResourceTypeRequestValidator()
    {
        RuleFor(x => x.TypeName)
            .NotEmpty().WithMessage("Resource type name is required.")
            .MaximumLength(50).WithMessage("Resource type name must not exceed 50 characters.");
    }
}

public sealed class UpdateResourceTypeRequestValidator : AbstractValidator<UpdateResourceTypeRequestDto>
{
    public UpdateResourceTypeRequestValidator()
    {
        RuleFor(x => x.TypeName)
            .NotEmpty().WithMessage("Resource type name is required.")
            .MaximumLength(50).WithMessage("Resource type name must not exceed 50 characters.");
    }
}

public sealed class CreateSubjectCategoryRequestValidator : AbstractValidator<CreateSubjectCategoryRequestDto>
{
    public CreateSubjectCategoryRequestValidator()
    {
        RuleFor(x => x.SubjectName)
            .NotEmpty().WithMessage("Subject category name is required.")
            .MaximumLength(80).WithMessage("Subject category name must not exceed 80 characters.");
    }
}

public sealed class UpdateSubjectCategoryRequestValidator : AbstractValidator<UpdateSubjectCategoryRequestDto>
{
    public UpdateSubjectCategoryRequestValidator()
    {
        RuleFor(x => x.SubjectName)
            .NotEmpty().WithMessage("Subject category name is required.")
            .MaximumLength(80).WithMessage("Subject category name must not exceed 80 characters.");
    }
}

public sealed class CreateMemberCategoryRequestValidator : AbstractValidator<CreateMemberCategoryRequestDto>
{
    private static readonly string[] AllowedIdTypes =
    [
        DomainConstants.IdTypes.University,
        DomainConstants.IdTypes.National
    ];

    public CreateMemberCategoryRequestValidator()
    {
        RuleFor(x => x.CategoryName)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(50).WithMessage("Category name must not exceed 50 characters.");

        RuleFor(x => x.IdType)
            .NotEmpty().WithMessage("ID type is required.")
            .Must(t => AllowedIdTypes.Contains(t?.Trim(), StringComparer.Ordinal))
            .WithMessage("ID type must be either 'University' or 'National'.");

        RuleFor(x => x.MaxLoans)
            .GreaterThanOrEqualTo(1).WithMessage("Maximum loans must be at least 1.");

        RuleFor(x => x.LoanDurationDays)
            .GreaterThanOrEqualTo(1).WithMessage("Loan duration must be at least 1 day.");

        RuleFor(x => x.MaxRenewals)
            .GreaterThanOrEqualTo(0).WithMessage("Maximum renewals cannot be negative.");

        RuleFor(x => x)
            .Must(x => x.RenewalAllowed || x.MaxRenewals == 0)
            .WithName(nameof(CreateMemberCategoryRequestDto.MaxRenewals))
            .WithMessage("Maximum renewals must be 0 when renewals are not allowed.");

        RuleFor(x => x)
            .Must(x => !x.RenewalAllowed || x.MaxRenewals >= 1)
            .WithName(nameof(CreateMemberCategoryRequestDto.MaxRenewals))
            .WithMessage("Maximum renewals must be at least 1 when renewals are allowed.");
    }
}

public sealed class UpdateMemberCategoryRequestValidator : AbstractValidator<UpdateMemberCategoryRequestDto>
{
    private static readonly string[] AllowedIdTypes =
    [
        DomainConstants.IdTypes.University,
        DomainConstants.IdTypes.National
    ];

    public UpdateMemberCategoryRequestValidator()
    {
        RuleFor(x => x.CategoryName)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(50).WithMessage("Category name must not exceed 50 characters.");

        RuleFor(x => x.IdType)
            .NotEmpty().WithMessage("ID type is required.")
            .Must(t => AllowedIdTypes.Contains(t?.Trim(), StringComparer.Ordinal))
            .WithMessage("ID type must be either 'University' or 'National'.");

        RuleFor(x => x.MaxLoans)
            .GreaterThanOrEqualTo(1).WithMessage("Maximum loans must be at least 1.");

        RuleFor(x => x.LoanDurationDays)
            .GreaterThanOrEqualTo(1).WithMessage("Loan duration must be at least 1 day.");

        RuleFor(x => x.MaxRenewals)
            .GreaterThanOrEqualTo(0).WithMessage("Maximum renewals cannot be negative.");

        RuleFor(x => x)
            .Must(x => x.RenewalAllowed || x.MaxRenewals == 0)
            .WithName(nameof(UpdateMemberCategoryRequestDto.MaxRenewals))
            .WithMessage("Maximum renewals must be 0 when renewals are not allowed.");

        RuleFor(x => x)
            .Must(x => !x.RenewalAllowed || x.MaxRenewals >= 1)
            .WithName(nameof(UpdateMemberCategoryRequestDto.MaxRenewals))
            .WithMessage("Maximum renewals must be at least 1 when renewals are allowed.");
    }
}
