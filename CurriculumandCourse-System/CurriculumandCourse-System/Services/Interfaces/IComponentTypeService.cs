using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentType;
namespace CurriculumandCourse_System.Services.Interfaces;

public interface IComponentTypeService
{
    Task<PagedResult<ComponentTypeDto>> GetAllAsync(
        ComponentTypeQueryParams query,
        CancellationToken cancellationToken = default);

    Task<ComponentTypeDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<ComponentTypeDto> CreateAsync(
        CreateComponentTypeDto dto,
        CancellationToken cancellationToken = default);

    Task<ComponentTypeDto?> UpdateAsync(
        int id,
        UpdateComponentTypeDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default);
}
