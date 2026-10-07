using CurriculumandCourse_System.Models.DTOs.User;

namespace CurriculumandCourse_System.Models.DTOs.Auth;

public sealed class AuthResponseDto
{
    public string Token { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public UserDto User { get; init; } = new();
}
