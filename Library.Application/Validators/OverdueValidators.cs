using FluentValidation;
using Library.Application.DTOs.Overdue;

namespace Library.Application.Validators;

public sealed class OverdueQueryValidator : AbstractValidator<OverdueQueryDto>
{
    public OverdueQueryValidator()
    {
        RuleFor(x => x.MemberCategoryId)
            .GreaterThan(0)
            .When(x => x.MemberCategoryId.HasValue);

        RuleFor(x => x.SortBy)
            .Must(x => string.IsNullOrWhiteSpace(x)
                       || string.Equals(x.Trim(), "overdueDays", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(x.Trim(), "dueDate", StringComparison.OrdinalIgnoreCase))
            .WithMessage("SortBy must be 'overdueDays' or 'dueDate'.");

        RuleFor(x => x.SortDirection)
            .Must(x => string.IsNullOrWhiteSpace(x)
                       || string.Equals(x.Trim(), "asc", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(x.Trim(), "desc", StringComparison.OrdinalIgnoreCase))
            .WithMessage("SortDirection must be 'asc' or 'desc'.");

        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
