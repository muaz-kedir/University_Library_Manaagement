using FluentValidation;
using Library.Application.DTOs.Loans;

namespace Library.Application.Validators;

public sealed class LoanListQueryValidator : AbstractValidator<LoanListQueryDto>
{
    public LoanListQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.MemberId)
            .GreaterThan(0).When(x => x.MemberId.HasValue)
            .WithMessage("MemberId must be greater than 0.");
    }
}

public sealed class CheckoutRequestValidator : AbstractValidator<CheckoutRequestDto>
{
    public CheckoutRequestValidator()
    {
        RuleFor(x => x.MemberId)
            .GreaterThan(0).WithMessage("A valid MemberId is required.");

        RuleFor(x => x)
            .Must(HasAtLeastOneCopy)
            .WithName("CopyIds")
            .WithMessage("At least one copy ID or barcode is required for checkout.");

        RuleFor(x => x.CopyIds)
            .Must(ids => ids!.All(id => id > 0))
            .WithMessage("All copy IDs must be greater than 0.")
            .Must(ids => ids!.Distinct().Count() == ids!.Count)
            .WithMessage("Duplicate copy IDs are not allowed in a single checkout.")
            .When(x => x.CopyIds is not null && x.CopyIds.Count > 0);

        RuleFor(x => x.Barcodes)
            .Must(codes => codes!.All(c => !string.IsNullOrWhiteSpace(c)))
            .WithMessage("Barcodes cannot be empty or whitespace.")
            .Must(codes => codes!.All(c => c.Trim().Length <= 50))
            .WithMessage("Each barcode must not exceed 50 characters.")
            .Must(codes => codes!.Select(c => c.Trim()).Distinct(StringComparer.Ordinal).Count() == codes!.Count)
            .WithMessage("Duplicate barcodes are not allowed in a single checkout.")
            .When(x => x.Barcodes is not null && x.Barcodes.Count > 0);
    }

    private static bool HasAtLeastOneCopy(CheckoutRequestDto request)
    {
        var hasIds = request.CopyIds is not null && request.CopyIds.Count > 0;
        var hasBarcodes = request.Barcodes is not null && request.Barcodes.Count > 0;
        return hasIds || hasBarcodes;
    }
}
