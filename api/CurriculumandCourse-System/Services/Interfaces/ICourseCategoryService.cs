using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CourseCategory;
namespace CurriculumandCourse_System.Services.Interfaces;
public interface ICourseCategoryService { Task<PagedResult<CourseCategoryDto>> GetAllAsync(CourseCategoryQueryParams query, CancellationToken ct = default); Task<CourseCategoryDto?> GetByIdAsync(int id, CancellationToken ct = default); Task<CourseCategoryDto> CreateAsync(SaveCourseCategoryDto dto, CancellationToken ct = default); Task<CourseCategoryDto?> UpdateAsync(int id, SaveCourseCategoryDto dto, CancellationToken ct = default); Task<bool> DeleteAsync(int id, CancellationToken ct = default); Task ReorderAsync(int id, ReorderRequest request, CancellationToken ct = default); }
