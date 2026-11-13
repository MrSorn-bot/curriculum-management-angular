using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ICourseCodeRequestService
{
    Task<PagedResult<CourseCodeRequestDto>> GetAllAsync(CourseCodeRequestQueryParams query, CancellationToken cancellationToken = default);
    Task<CourseCodeRequestDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CourseCodeRequestDto> CreateAsync(CreateCourseCodeRequestDto dto, CancellationToken cancellationToken = default);
    Task<CourseCodeRequestDto?> UpdateAsync(int id, UpdateCourseCodeRequestDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourseCurriculumUsageDto>> GetCurriculumUsagesAsync(int? courseId, CancellationToken cancellationToken = default);
}
