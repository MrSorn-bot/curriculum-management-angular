using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.GroupType;
namespace CurriculumandCourse_System.Services.Interfaces;

public interface IGroupTypeService
{
    Task<PagedResult<GroupTypeDto>> GetAllAsync(
        GroupTypeQueryParams query,
        CancellationToken cancellationToken = default);

    Task<GroupTypeDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<GroupTypeDto> CreateAsync(
        CreateGroupTypeDto dto,
        CancellationToken cancellationToken = default);

    Task<GroupTypeDto?> UpdateAsync(
        int id,
        UpdateGroupTypeDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default);
}
