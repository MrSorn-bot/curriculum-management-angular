using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ILecturerMajorRoleService
{
    /// <param name="includePrivate">False for visitors: leaves out the staff's remark, in the results and in the search.</param>
    Task<PagedResult<LecturerMajorRoleDto>> GetAllAsync(
        LecturerMajorRoleQueryParams query,
        bool includePrivate,
        CancellationToken cancellationToken = default);

    Task<LecturerMajorRoleDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<LecturerMajorRoleDto> CreateAsync(
        CreateLecturerMajorRoleDto dto,
        CancellationToken cancellationToken = default);

    Task<LecturerMajorRoleDto?> UpdateAsync(
        int id,
        UpdateLecturerMajorRoleDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default);
}
