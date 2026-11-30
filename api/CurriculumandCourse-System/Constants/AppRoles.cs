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
}

public static class AppPolicies
{
    public const string ReadOnly = "ReadOnly";
    public const string StaffOnly = "StaffOnly";
    public const string AdminOnly = "AdminOnly";
}
