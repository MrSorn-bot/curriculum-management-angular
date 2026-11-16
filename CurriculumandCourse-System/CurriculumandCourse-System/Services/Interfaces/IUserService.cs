using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.User;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserDto>> GetAllAsync(
        UserQueryParams query,
        CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default);

    Task<UserDto> CreateAsync(
        CreateUserDto dto,
        CancellationToken cancellationToken = default);

    // actingUserId: the admin making the change; used to stop admins demoting, disabling
    // or deleting themselves.
    Task<UserDto?> UpdateRoleAsync(
        string id,
        UpdateUserRoleDto dto,
        string? actingUserId,
        CancellationToken cancellationToken = default);

    Task<UserDto?> UpdateStatusAsync(
        string id,
        UpdateUserStatusDto dto,
        string? actingUserId,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string id,
        string? actingUserId,
        CancellationToken cancellationToken = default);
}
