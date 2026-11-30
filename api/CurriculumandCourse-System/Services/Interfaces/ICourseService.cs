using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Course;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ICourseService
{
    Task<PagedResult<CourseDto>> GetAllAsync(
        CourseQueryParams query,
        CancellationToken cancellationToken = default);

    Task<CourseDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<CourseDto> CreateAsync(
        CreateCourseDto dto,
        CancellationToken cancellationToken = default);

    Task<CourseDto?> UpdateAsync(
        int id,
        UpdateCourseDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
