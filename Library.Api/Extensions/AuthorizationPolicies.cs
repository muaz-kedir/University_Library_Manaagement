namespace Library.Api.Extensions;

/// <summary>
/// Named authorization policies matching ULMS role boundaries (BR-08, BR-23, BR-26, BR-27, BR-37).
/// </summary>
public static class AuthorizationPolicies
{
    public const string StaffOnly = "StaffOnly";
    public const string ManagerOnly = "ManagerOnly";
}
