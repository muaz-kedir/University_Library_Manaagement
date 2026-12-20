using FluentValidation;
using Library.Application.DTOs.Staff;
using Library.Domain.Constants;

namespace Library.Application.Validators;

public sealed class CreateStaffRequestValidator : AbstractValidator<CreateStaffRequestDto>
{
    private static readonly string[] AllowedRoles =
    [
        DomainConstants.RoleNames.Manager,
        DomainConstants.RoleNames.Assistant
    ];

    public CreateStaffRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(100).WithMessage("Full name must not exceed 100 characters.");

        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Username is required.")
            .MinimumLength(3).WithMessage("Username must be at least 3 characters.")
            .MaximumLength(50).WithMessage("Username must not exceed 50 characters.")
            .Matches(@"^[A-Za-z0-9._-]+$").WithMessage("Username may only contain letters, numbers, dots, underscores, and hyphens.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(150).WithMessage("Email must not exceed 150 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(128).WithMessage("Password must not exceed 128 characters.")
            .Matches(@"[A-Za-z]").WithMessage("Password must contain at least one letter.")
            .Matches(@"\d").WithMessage("Password must contain at least one digit.");

        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("Role is required.")
            .Must(r => AllowedRoles.Contains(r?.Trim(), StringComparer.Ordinal))
            .WithMessage("Role must be either 'Manager' or 'Assistant'.");
    }
}

public sealed class UpdateStaffRequestValidator : AbstractValidator<UpdateStaffRequestDto>
{
    public UpdateStaffRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(100).WithMessage("Full name must not exceed 100 characters.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(150).WithMessage("Email must not exceed 150 characters.");
    }
}

public sealed class ChangeStaffRoleRequestValidator : AbstractValidator<ChangeStaffRoleRequestDto>
{
    private static readonly string[] AllowedRoles =
    [
        DomainConstants.RoleNames.Manager,
        DomainConstants.RoleNames.Assistant
    ];

    public ChangeStaffRoleRequestValidator()
    {
        RuleFor(x => x.Role)
            .NotEmpty().WithMessage("Role is required.")
            .Must(r => AllowedRoles.Contains(r?.Trim(), StringComparer.Ordinal))
            .WithMessage("Role must be either 'Manager' or 'Assistant'.");
    }
}

public sealed class StaffListQueryValidator : AbstractValidator<StaffListQueryDto>
{
    public StaffListQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}
