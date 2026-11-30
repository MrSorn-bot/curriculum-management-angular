namespace CurriculumandCourse_System.Models.DTOs.User;

public sealed class UserDto
{
    public string Id { get; init; } = string.Empty;
    public string? UserName { get; init; }
    public string? Email { get; init; }
    public string? FullName { get; init; }
    public string? PhoneNumber { get; init; }
    public string? ProfileImageUrl { get; init; }
    public bool EmailConfirmed { get; init; }
    public bool IsActive { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public IReadOnlyList<string> Roles { get; init; } = [];
}
