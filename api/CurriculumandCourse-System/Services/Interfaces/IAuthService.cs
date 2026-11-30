using System.Security.Claims;
using CurriculumandCourse_System.Models.DTOs.Auth;
using CurriculumandCourse_System.Models.DTOs.User;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(
        LoginRequestDto dto,
        CancellationToken cancellationToken = default);

    Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto dto,
        CancellationToken cancellationToken = default);

    Task<UserDto?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default);

    Task<UserDto?> UpdateCurrentUserAsync(
        ClaimsPrincipal principal,
        UpdateMyProfileDto dto,
        CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        ClaimsPrincipal principal,
        ChangeMyPasswordDto dto,
        CancellationToken cancellationToken = default);

    Task<string?> UploadProfileImageAsync(
        ClaimsPrincipal principal,
        IFormFile? image,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteProfileImageAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default);
}
