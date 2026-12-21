using System.Text.RegularExpressions;
using FluentValidation;
using Library.Application.DTOs.Authors;
using Library.Application.DTOs.Public;
using Library.Application.DTOs.Resources;
using Library.Domain.Constants;

namespace Library.Application.Validators;

public sealed class PublicCatalogQueryValidator : AbstractValidator<PublicCatalogQueryDto>
{
    public PublicCatalogQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.ResourceTypeId)
            .GreaterThan(0).When(x => x.ResourceTypeId.HasValue)
            .WithMessage("ResourceTypeId must be greater than 0.");

        RuleFor(x => x.SubjectCategoryId)
            .GreaterThan(0).When(x => x.SubjectCategoryId.HasValue)
            .WithMessage("SubjectCategoryId must be greater than 0.");
    }
}

public sealed class AuthorListQueryValidator : AbstractValidator<AuthorListQueryDto>
{
    public AuthorListQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");
    }
}

public sealed class CreateAuthorRequestValidator : AbstractValidator<CreateAuthorRequestDto>
{
    public CreateAuthorRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Author full name is required.")
            .MaximumLength(150).WithMessage("Author full name must not exceed 150 characters.");
    }
}

public sealed class UpdateAuthorRequestValidator : AbstractValidator<UpdateAuthorRequestDto>
{
    public UpdateAuthorRequestValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Author full name is required.")
            .MaximumLength(150).WithMessage("Author full name must not exceed 150 characters.");
    }
}

public sealed class ResourceListQueryValidator : AbstractValidator<ResourceListQueryDto>
{
    private static readonly string[] AllowedStatuses =
    [
        DomainConstants.ResourceStatuses.Active,
        DomainConstants.ResourceStatuses.Archived
    ];

    public ResourceListQueryValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("Page must be at least 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize must be between 1 and 100.");

        RuleFor(x => x.ResourceTypeId)
            .GreaterThan(0).When(x => x.ResourceTypeId.HasValue)
            .WithMessage("ResourceTypeId must be greater than 0.");

        RuleFor(x => x.SubjectCategoryId)
            .GreaterThan(0).When(x => x.SubjectCategoryId.HasValue)
            .WithMessage("SubjectCategoryId must be greater than 0.");

        RuleFor(x => x.Status)
            .Must(s => AllowedStatuses.Contains(s!.Trim(), StringComparer.Ordinal))
            .When(x => !string.IsNullOrWhiteSpace(x.Status))
            .WithMessage("Status must be either 'Active' or 'Archived'.");
    }
}

public sealed class CreateResourceRequestValidator : AbstractValidator<CreateResourceRequestDto>
{
    public CreateResourceRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(250).WithMessage("Title must not exceed 250 characters.");

        RuleFor(x => x.ResourceTypeId)
            .GreaterThan(0).WithMessage("A valid ResourceTypeId is required.");

        RuleFor(x => x.SubjectCategoryId)
            .GreaterThan(0).WithMessage("A valid SubjectCategoryId is required.");

        RuleFor(x => x.PublicationYear)
            .InclusiveBetween(1000, 9999)
            .WithMessage("Publication year must be between 1000 and 9999.");

        RuleFor(x => x.Publisher)
            .MaximumLength(150).WithMessage("Publisher must not exceed 150 characters.")
            .When(x => x.Publisher is not null);

        RuleFor(x => x.IsbnIssn)
            .MaximumLength(20).WithMessage("ISBN/ISSN must not exceed 20 characters.")
            .Must(ResourceValidationRules.IsValidIsbnOrIssn)
            .WithMessage("ISBN/ISSN must be a valid ISBN-10, ISBN-13, or ISSN format.")
            .When(x => !string.IsNullOrWhiteSpace(x.IsbnIssn));

        RuleFor(x => x.ShelfLocation)
            .MaximumLength(50).WithMessage("Shelf location must not exceed 50 characters.")
            .When(x => x.ShelfLocation is not null);

        RuleFor(x => x.CoverImagePath)
            .MaximumLength(260).WithMessage("Cover image path must not exceed 260 characters.")
            .Must(ResourceValidationRules.IsValidCoverImageExtension)
            .WithMessage("Cover image path must end with .jpg, .jpeg, or .png.")
            .When(x => !string.IsNullOrWhiteSpace(x.CoverImagePath));

        RuleFor(x => x.AuthorIds)
            .Must(ids => ids!.Count <= 255)
            .WithMessage("A resource cannot have more than 255 authors.")
            .Must(ids => ids!.All(id => id > 0))
            .WithMessage("All author IDs must be greater than 0.")
            .Must(ids => ids!.Distinct().Count() == ids!.Count)
            .WithMessage("Duplicate author IDs are not allowed for the same resource.")
            .When(x => x.AuthorIds is not null);
    }
}

public sealed class UpdateResourceRequestValidator : AbstractValidator<UpdateResourceRequestDto>
{
    public UpdateResourceRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(250).WithMessage("Title must not exceed 250 characters.");

        RuleFor(x => x.ResourceTypeId)
            .GreaterThan(0).WithMessage("A valid ResourceTypeId is required.");

        RuleFor(x => x.SubjectCategoryId)
            .GreaterThan(0).WithMessage("A valid SubjectCategoryId is required.");

        RuleFor(x => x.PublicationYear)
            .InclusiveBetween(1000, 9999)
            .WithMessage("Publication year must be between 1000 and 9999.");

        RuleFor(x => x.Publisher)
            .MaximumLength(150).WithMessage("Publisher must not exceed 150 characters.")
            .When(x => x.Publisher is not null);

        RuleFor(x => x.IsbnIssn)
            .MaximumLength(20).WithMessage("ISBN/ISSN must not exceed 20 characters.")
            .Must(ResourceValidationRules.IsValidIsbnOrIssn)
            .WithMessage("ISBN/ISSN must be a valid ISBN-10, ISBN-13, or ISSN format.")
            .When(x => !string.IsNullOrWhiteSpace(x.IsbnIssn));

        RuleFor(x => x.ShelfLocation)
            .MaximumLength(50).WithMessage("Shelf location must not exceed 50 characters.")
            .When(x => x.ShelfLocation is not null);

        RuleFor(x => x.CoverImagePath)
            .MaximumLength(260).WithMessage("Cover image path must not exceed 260 characters.")
            .Must(ResourceValidationRules.IsValidCoverImageExtension)
            .WithMessage("Cover image path must end with .jpg, .jpeg, or .png.")
            .When(x => !string.IsNullOrWhiteSpace(x.CoverImagePath));
    }
}

public sealed class AddResourceAuthorRequestValidator : AbstractValidator<AddResourceAuthorRequestDto>
{
    public AddResourceAuthorRequestValidator()
    {
        RuleFor(x => x.AuthorId)
            .GreaterThan(0).WithMessage("A valid AuthorId is required.");
    }
}

public sealed class ReplaceResourceAuthorsRequestValidator : AbstractValidator<ReplaceResourceAuthorsRequestDto>
{
    public ReplaceResourceAuthorsRequestValidator()
    {
        RuleFor(x => x.AuthorIds)
            .NotNull().WithMessage("AuthorIds list is required.")
            .Must(ids => ids.Count <= 255)
            .WithMessage("A resource cannot have more than 255 authors.")
            .Must(ids => ids.All(id => id > 0))
            .WithMessage("All author IDs must be greater than 0.")
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Duplicate author IDs are not allowed for the same resource.");
    }
}

internal static partial class ResourceValidationRules
{
    [GeneratedRegex(@"^(?:\d{9}[\dXx]|\d{13}|\d{7}[\dXx])$")]
    private static partial Regex CompactIsbnIssnRegex();

    public static bool IsValidIsbnOrIssn(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return true;
        }

        var compact = value.Replace("-", string.Empty, StringComparison.Ordinal)
                           .Replace(" ", string.Empty, StringComparison.Ordinal);
        return CompactIsbnIssnRegex().IsMatch(compact);
    }

    public static bool IsValidCoverImageExtension(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return true;
        }

        var ext = Path.GetExtension(path.Trim());
        return string.Equals(ext, ".jpg", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(ext, ".jpeg", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(ext, ".png", StringComparison.OrdinalIgnoreCase);
    }
}
