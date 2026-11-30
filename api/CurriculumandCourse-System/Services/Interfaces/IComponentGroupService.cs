using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentGroup;
namespace CurriculumandCourse_System.Services.Interfaces;

public interface IComponentGroupService
{
    Task<PagedResult<ComponentGroupDto>> GetAllAsync(
        ComponentGroupQueryParams query,
        CancellationToken cancellationToken = default);

    Task<ComponentGroupDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ComponentGroupDto> CreateAsync(
        CreateComponentGroupDto dto,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ComponentGroupDto>> CreateRangeAsync(
        IEnumerable<CreateComponentGroupDto> dtos,
        CancellationToken cancellationToken = default);

    Task<ComponentGroupDto?> UpdateAsync(
        int id,
        UpdateComponentGroupDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
    Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default);
}
