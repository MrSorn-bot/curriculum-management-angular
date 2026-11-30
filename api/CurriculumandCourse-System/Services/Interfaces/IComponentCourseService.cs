using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentCourse;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IComponentCourseService
{
    Task<PagedResult<ComponentCourseDto>> GetAllAsync(
        ComponentCourseQueryParams query,
        CancellationToken cancellationToken = default);

    Task<ComponentCourseDto?> GetByKeyAsync(
        int componentGroupId,
        int courseId,
        CancellationToken cancellationToken = default);

    Task<ComponentCourseDto> CreateAsync(
        CreateComponentCourseDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int componentGroupId,
        int courseId,
        CancellationToken cancellationToken = default);
}
