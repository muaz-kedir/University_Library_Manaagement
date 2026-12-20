using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Library.Application.DTOs.Auth;
using Library.Application.DTOs.Staff;
using Library.Application.Interfaces;
using Library.Application.Validators;
using Library.Infrastructure.Services;
using Microsoft.Extensions.Options;
using Xunit;

namespace Library.Tests.Unit;

public class AuthAndStaffUnitTests
{
    private sealed class FixedClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow => utcNow;
        public TimeZoneInfo LibraryTimeZone => TimeZoneInfo.Utc;
        public DateOnly LibraryToday => DateOnly.FromDateTime(utcNow);
    }

    [Fact]
    public void JwtTokenService_GeneratesValidTokenWithExpectedClaimsAndExpiration()
    {
        var now = new DateTime(2027, 1, 10, 8, 0, 0, DateTimeKind.Utc);
        var settings = Options.Create(new JwtTokenSettings
        {
            Issuer = "HaramayaULMS",
            Audience = "HaramayaULMS.Staff",
            SecretKey = "SuperSecretUnitTestKeyWithOver32Characters!",
            ExpirationMinutes = 45
        });

        var service = new JwtTokenService(settings, new FixedClock(now));
        var result = service.GenerateToken(42, "selamawit", "Manager");

        Assert.False(string.IsNullOrWhiteSpace(result.Token));
        Assert.Equal(now.AddMinutes(45), result.ExpiresAtUtc);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(result.Token);
        Assert.Equal("HaramayaULMS", jwt.Issuer);
        Assert.Contains("HaramayaULMS.Staff", jwt.Audiences);
        Assert.Equal("42", jwt.Claims.First(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("selamawit", jwt.Claims.First(c => c.Type == ClaimTypes.Name).Value);
        Assert.Equal("Manager", jwt.Claims.First(c => c.Type == ClaimTypes.Role).Value);
        Assert.NotNull(jwt.Claims.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Jti));
    }

    [Theory]
    [InlineData("", "aud", "0123456789abcdef0123456789abcdef", 60)]
    [InlineData("iss", "", "0123456789abcdef0123456789abcdef", 60)]
    [InlineData("iss", "aud", "too-short", 60)]
    [InlineData("iss", "aud", "0123456789abcdef0123456789abcdef", 0)]
    public void JwtTokenService_RejectsInvalidConfiguration(string issuer, string audience, string key, int minutes)
    {
        var service = new JwtTokenService(
            Options.Create(new JwtTokenSettings
            {
                Issuer = issuer,
                Audience = audience,
                SecretKey = key,
                ExpirationMinutes = minutes
            }),
            new FixedClock(DateTime.UtcNow));

        Assert.Throws<InvalidOperationException>(() => service.GenerateToken(1, "user", "Assistant"));
    }

    [Fact]
    public void PasswordHasher_VerifiesCorrectPasswordAndRejectsIncorrect()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.Hash("Library#2027");

        Assert.NotEqual("Library#2027", hash);
        Assert.True(hasher.Verify("Library#2027", hash));
        Assert.False(hasher.Verify("Wrong#2027", hash));
        Assert.False(hasher.Verify("", hash));
    }

    [Fact]
    public void CreateStaffValidator_EnforcesRequiredFieldsPasswordStrengthAndApprovedRoles()
    {
        var validator = new CreateStaffRequestValidator();

        var valid = validator.Validate(new CreateStaffRequestDto
        {
            FullName = "Hana Tadesse",
            Username = "hana.tadesse",
            Email = "hana@haramaya.edu.et",
            Password = "Password1",
            Role = "Assistant"
        });
        Assert.True(valid.IsValid);

        var invalid = validator.Validate(new CreateStaffRequestDto
        {
            FullName = "",
            Username = "ab",
            Email = "not-an-email",
            Password = "short",
            Role = "SuperAdmin"
        });
        Assert.False(invalid.IsValid);
        Assert.Contains(invalid.Errors, e => e.PropertyName == "FullName");
        Assert.Contains(invalid.Errors, e => e.PropertyName == "Username");
        Assert.Contains(invalid.Errors, e => e.PropertyName == "Email");
        Assert.Contains(invalid.Errors, e => e.PropertyName == "Password");
        Assert.Contains(invalid.Errors, e => e.PropertyName == "Role");
    }

    [Fact]
    public void LoginAndRoleAndPaginationValidators_RejectInvalidInputs()
    {
        Assert.False(new LoginRequestValidator().Validate(new LoginRequestDto()).IsValid);
        Assert.False(new ChangeStaffRoleRequestValidator().Validate(new ChangeStaffRoleRequestDto { Role = "Admin" }).IsValid);
        Assert.True(new ChangeStaffRoleRequestValidator().Validate(new ChangeStaffRoleRequestDto { Role = "Manager" }).IsValid);
        Assert.False(new StaffListQueryValidator().Validate(new StaffListQueryDto { Page = 0, PageSize = 500 }).IsValid);
        Assert.True(new StaffListQueryValidator().Validate(new StaffListQueryDto { Page = 1, PageSize = 20 }).IsValid);
        Assert.False(new UpdateStaffRequestValidator().Validate(new UpdateStaffRequestDto { FullName = "", Email = "bad" }).IsValid);
    }
}
