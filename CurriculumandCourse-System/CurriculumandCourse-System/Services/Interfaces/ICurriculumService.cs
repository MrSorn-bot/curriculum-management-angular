using CurriculumandCourse_System.Models.DTOs.Curriculum;
using CurriculumandCourse_System.Models.DTOs.Common;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ICurriculumService
{
    Task<PagedResult<CurriculumDto>> GetAllAsync(CurriculumQueryParams query, CancellationToken cancellationToken = default);
    Task<CurriculumDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CurriculumDto> CreateAsync(CreateCurriculumDto dto, CancellationToken cancellationToken = default);
    Task<CurriculumDto?> UpdateAsync(int id, UpdateCurriculumDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<CurriculumDto?> SetTqf2FileAsync(int id, IFormFile file, CancellationToken cancellationToken = default);
    Task<CurriculumDto?> DeleteTqf2FileAsync(int id, string filePath, CancellationToken cancellationToken = default);
}
