using System.Security.Claims;

namespace CurriculumandCourse_System.Constants;

public static class AppRoles
{
    public const string User = "User";
    public const string Staff = "Staff";
    public const string Admin = "Admin";

    public static readonly string[] All =
    [
        User,
        Staff,
        Admin
    ];

    /// <summary>Signed in with a role; false for visitors, who read the public endpoints without a token.</summary>
    public static bool IsMember(this ClaimsPrincipal user) => All.Any(user.IsInRole);
}

public static class AppPolicies
{
    public const string ReadOnly = "ReadOnly";
    public const string StaffOnly = "StaffOnly";
    public const string AdminOnly = "AdminOnly";
}
