using FluentValidation;
using Library.Application.DTOs.CopyResolutions;

namespace Library.Application.Validators;

public sealed class CopyResolutionRequestValidator : AbstractValidator<CopyResolutionRequestDto>
{
    public CopyResolutionRequestValidator()
    {
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason))
            .WithMessage("A resolution reason is required.")
            .MaximumLength(300)
            .WithMessage("Reason must not exceed 300 characters.");
    }
}

public sealed class ReplaceLostCopyRequestValidator : AbstractValidator<ReplaceLostCopyRequestDto>
{
    public ReplaceLostCopyRequestValidator()
    {
        RuleFor(x => x.Reason)
            .Must(reason => !string.IsNullOrWhiteSpace(reason))
            .WithMessage("A resolution reason is required.")
            .MaximumLength(300)
            .WithMessage("Reason must not exceed 300 characters.");

        RuleFor(x => x.Barcode)
            .MaximumLength(50)
            .WithMessage("Barcode must not exceed 50 characters.")
            .When(x => x.Barcode is not null);

        RuleFor(x => x.Notes)
            .MaximumLength(300)
            .WithMessage("Notes must not exceed 300 characters.")
            .When(x => x.Notes is not null);
    }
}
