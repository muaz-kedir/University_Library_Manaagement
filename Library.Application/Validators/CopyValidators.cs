using FluentValidation;
using Library.Application.DTOs.Copies;
using Library.Domain.Constants;

namespace Library.Application.Validators;

public sealed class CopyListQueryValidator : AbstractValidator<CopyListQueryDto>
{
    private static readonly string[] AllowedStatuses =
    [
        DomainConstants.CopyStatuses.Available,
        DomainConstants.CopyStatuses.Borrowed,
        DomainConstants.CopyStatuses.Reserved,
        DomainConstants.CopyStatuses.Damaged,
        DomainConstants.CopyStatuses.Lost,
        DomainConstants.CopyStatuses.Archived
    ];

    public CopyListQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.ResourceId)
            .GreaterThan(0).When(x => x.ResourceId.HasValue)
            .WithMessage("ResourceId must be greater than 0.");

        RuleFor(x => x.Status)
            .Must(s => AllowedStatuses.Contains(s!.Trim(), StringComparer.Ordinal))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage("Status must be one of: Available, Borrowed, Reserved, Damaged, Lost, Archived.");
    }
}

public sealed class CreateCopyRequestValidator : AbstractValidator<CreateCopyRequestDto>
{
    public CreateCopyRequestValidator()
    {
        RuleFor(x => x.Barcode)
            .MaximumLength(50).WithMessage("Barcode must not exceed 50 characters.")
            .When(x => x.Barcode is not null);

        RuleFor(x => x.Notes)
            .MaximumLength(300).WithMessage("Notes must not exceed 300 characters.")
            .When(x => x.Notes is not null);
    }
}

public sealed class UpdateCopyRequestValidator : AbstractValidator<UpdateCopyRequestDto>
{
    public UpdateCopyRequestValidator()
    {
        RuleFor(x => x.Barcode)
            .MaximumLength(50).WithMessage("Barcode must not exceed 50 characters.")
            .When(x => x.Barcode is not null);

        RuleFor(x => x.Notes)
            .MaximumLength(300).WithMessage("Notes must not exceed 300 characters.")
            .When(x => x.Notes is not null);
    }
}
