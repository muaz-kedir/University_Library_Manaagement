using Library.Application.DTOs.Members;
using Library.Application.Validators;
using Xunit;

namespace Library.Tests.Unit;

public sealed class MemberValidatorsUnitTests
{
    [Theory]
    [InlineData("University", "HU-0101/26", "Abebe Kebede", 1, "abebe@haramaya.edu.et", "+251911000001", true)]
    [InlineData("National", "ET-99887766", "Dr. Sara Ali", 4, "sara@example.org", "+251911000002", true)]
    [InlineData("Passport", "P123", "Bad IdType", 1, "a@b.com", "0911", false)]
    [InlineData("university", "HU-0101/26", "Lower IdType", 1, "a@b.com", "0911", false)]
    [InlineData("University", "", "Missing IdNumber", 1, "a@b.com", "0911", false)]
    [InlineData("University", "HU-0101/26", "", 1, "a@b.com", "0911", false)]
    [InlineData("University", "HU-0101/26", "Bad Cat", 0, "a@b.com", "0911", false)]
    [InlineData("University", "HU-0101/26", "Missing Email", 1, "", "0911", false)]
    [InlineData("University", "HU-0101/26", "Invalid Email", 1, "not-an-email", "0911", false)]
    [InlineData("University", "HU-0101/26", "Missing Phone", 1, "a@b.com", "", false)]
    public void RegisterMemberValidator_ValidatesRequiredFieldsAndFormats(
        string idType,
        string idNumber,
        string fullName,
        int categoryId,
        string email,
        string phone,
        bool expectedValid)
    {
        var validator = new RegisterMemberRequestValidator();
        var result = validator.Validate(new RegisterMemberRequestDto
        {
            IdType = idType,
            IdNumber = idNumber,
            FullName = fullName,
            MemberCategoryId = categoryId,
            Email = email,
            Phone = phone
        });
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void RegisterMemberValidator_EnforcesMaxLengths()
    {
        var validator = new RegisterMemberRequestValidator();
        var valid = new RegisterMemberRequestDto
        {
            IdType = "University",
            IdNumber = new string('1', 30),
            FullName = new string('A', 100),
            MemberCategoryId = 1,
            Email = "member@haramaya.edu.et",
            Phone = new string('9', 20)
        };
        Assert.True(validator.Validate(valid).IsValid);
        Assert.False(validator.Validate(valid with { IdNumber = new string('1', 31) }).IsValid);
        Assert.False(validator.Validate(valid with { FullName = new string('A', 101) }).IsValid);
        Assert.False(validator.Validate(valid with { Phone = new string('9', 21) }).IsValid);
    }

    [Theory]
    [InlineData("Policy violation", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public void ChangeMemberStatusValidator_RequiresNonEmptyReason(string reason, bool expectedValid)
    {
        var validator = new ChangeMemberStatusRequestValidator();
        Assert.Equal(expectedValid, validator.Validate(new ChangeMemberStatusRequestDto { Reason = reason }).IsValid);
    }

    [Fact]
    public void ChangeMemberStatusValidator_EnforcesReasonMaxLength300()
    {
        var validator = new ChangeMemberStatusRequestValidator();
        Assert.True(validator.Validate(new ChangeMemberStatusRequestDto { Reason = new string('R', 300) }).IsValid);
        Assert.False(validator.Validate(new ChangeMemberStatusRequestDto { Reason = new string('R', 301) }).IsValid);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("Active", true)]
    [InlineData("Suspended", true)]
    [InlineData("Inactive", true)]
    [InlineData("active", false)]
    [InlineData("Banned", false)]
    public void MemberListQueryValidator_ValidatesApprovedStatuses(string? status, bool expectedValid)
    {
        var validator = new MemberListQueryValidator();
        Assert.Equal(expectedValid, validator.Validate(new MemberListQueryDto { Status = status }).IsValid);
    }

    [Fact]
    public void UpdateMemberValidator_ValidatesEditableFields()
    {
        var validator = new UpdateMemberRequestValidator();
        Assert.True(validator.Validate(new UpdateMemberRequestDto
        {
            FullName = "Updated Name",
            MemberCategoryId = 2,
            Email = "updated@haramaya.edu.et",
            Phone = "+251911223344"
        }).IsValid);
        Assert.False(validator.Validate(new UpdateMemberRequestDto
        {
            FullName = "Updated Name",
            MemberCategoryId = 0,
            Email = "bad",
            Phone = ""
        }).IsValid);
    }
}
