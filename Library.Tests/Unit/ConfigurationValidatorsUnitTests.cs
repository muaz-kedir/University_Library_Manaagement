using Library.Application.DTOs.Configuration;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class ConfigurationValidatorsUnitTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(24, true)]
    [InlineData(168, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void UpdateLibrarySettingsValidator_ValidatesCollectionPeriodHours(int hours, bool expectedValid)
    {
        var validator = new UpdateLibrarySettingsRequestValidator();
        var result = validator.Validate(new UpdateLibrarySettingsRequestDto { CollectionPeriodHours = hours });
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Theory]
    [InlineData("Thesis", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void ResourceTypeValidators_ValidateNamePresence(string name, bool expectedValid)
    {
        var createValidator = new CreateResourceTypeRequestValidator();
        var updateValidator = new UpdateResourceTypeRequestValidator();

        Assert.Equal(expectedValid, createValidator.Validate(new CreateResourceTypeRequestDto { TypeName = name }).IsValid);
        Assert.Equal(expectedValid, updateValidator.Validate(new UpdateResourceTypeRequestDto { TypeName = name }).IsValid);
    }

    [Fact]
    public void ResourceTypeValidators_EnforceMaxLength50()
    {
        var createValidator = new CreateResourceTypeRequestValidator();
        var updateValidator = new UpdateResourceTypeRequestValidator();

        Assert.True(createValidator.Validate(new CreateResourceTypeRequestDto { TypeName = new string('A', 50) }).IsValid);
        Assert.False(createValidator.Validate(new CreateResourceTypeRequestDto { TypeName = new string('A', 51) }).IsValid);
        Assert.True(updateValidator.Validate(new UpdateResourceTypeRequestDto { TypeName = new string('A', 50) }).IsValid);
        Assert.False(updateValidator.Validate(new UpdateResourceTypeRequestDto { TypeName = new string('A', 51) }).IsValid);
    }

    [Theory]
    [InlineData("Physics", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void SubjectCategoryValidators_ValidateNamePresence(string name, bool expectedValid)
    {
        var createValidator = new CreateSubjectCategoryRequestValidator();
        var updateValidator = new UpdateSubjectCategoryRequestValidator();

        Assert.Equal(expectedValid, createValidator.Validate(new CreateSubjectCategoryRequestDto { SubjectName = name }).IsValid);
        Assert.Equal(expectedValid, updateValidator.Validate(new UpdateSubjectCategoryRequestDto { SubjectName = name }).IsValid);
    }

    [Fact]
    public void SubjectCategoryValidators_EnforceMaxLength80()
    {
        var createValidator = new CreateSubjectCategoryRequestValidator();
        var updateValidator = new UpdateSubjectCategoryRequestValidator();

        Assert.True(createValidator.Validate(new CreateSubjectCategoryRequestDto { SubjectName = new string('S', 80) }).IsValid);
        Assert.False(createValidator.Validate(new CreateSubjectCategoryRequestDto { SubjectName = new string('S', 81) }).IsValid);
        Assert.True(updateValidator.Validate(new UpdateSubjectCategoryRequestDto { SubjectName = new string('S', 80) }).IsValid);
        Assert.False(updateValidator.Validate(new UpdateSubjectCategoryRequestDto { SubjectName = new string('S', 81) }).IsValid);
    }

    [Theory]
    [InlineData("Postgraduates", "University", 5, 21, 2, true, true)]
    [InlineData("Community Readers", "National", 2, 14, 0, false, true)]
    [InlineData("", "University", 5, 21, 2, true, false)]
    [InlineData("BadId", "Passport", 5, 21, 2, true, false)]
    [InlineData("BadIdLower", "university", 5, 21, 2, true, false)]
    [InlineData("ZeroLoans", "University", 0, 21, 1, true, false)]
    [InlineData("ZeroDays", "University", 3, 0, 1, true, false)]
    [InlineData("NegativeRenewals", "University", 3, 14, -1, false, false)]
    [InlineData("DisallowedWithRenewals", "National", 3, 14, 1, false, false)]
    [InlineData("AllowedWithZeroRenewals", "University", 3, 14, 0, true, false)]
    public void MemberCategoryValidators_ValidateLimitsIdTypeAndRenewalConsistency(
        string name,
        string idType,
        int maxLoans,
        int loanDurationDays,
        int maxRenewals,
        bool renewalAllowed,
        bool expectedValid)
    {
        var createValidator = new CreateMemberCategoryRequestValidator();
        var updateValidator = new UpdateMemberCategoryRequestValidator();

        var createResult = createValidator.Validate(new CreateMemberCategoryRequestDto
        {
            CategoryName = name,
            IdType = idType,
            MaxLoans = maxLoans,
            LoanDurationDays = loanDurationDays,
            MaxRenewals = maxRenewals,
            RenewalAllowed = renewalAllowed
        });

        var updateResult = updateValidator.Validate(new UpdateMemberCategoryRequestDto
        {
            CategoryName = name,
            IdType = idType,
            MaxLoans = maxLoans,
            LoanDurationDays = loanDurationDays,
            MaxRenewals = maxRenewals,
            RenewalAllowed = renewalAllowed
        });

        Assert.Equal(expectedValid, createResult.IsValid);
        Assert.Equal(expectedValid, updateResult.IsValid);
    }

    [Fact]
    public void MemberCategoryValidators_EnforceMaxLength50()
    {
        var validator = new CreateMemberCategoryRequestValidator();
        var valid = validator.Validate(new CreateMemberCategoryRequestDto
        {
            CategoryName = new string('M', 50),
            IdType = "University",
            MaxLoans = 2,
            LoanDurationDays = 7,
            MaxRenewals = 1,
            RenewalAllowed = true
        });
        var invalid = validator.Validate(new CreateMemberCategoryRequestDto
        {
            CategoryName = new string('M', 51),
            IdType = "University",
            MaxLoans = 2,
            LoanDurationDays = 7,
            MaxRenewals = 1,
            RenewalAllowed = true
        });

        Assert.True(valid.IsValid);
        Assert.False(invalid.IsValid);
    }
}
