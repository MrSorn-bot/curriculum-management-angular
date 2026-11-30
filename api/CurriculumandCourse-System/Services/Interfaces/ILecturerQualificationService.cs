using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.LecturerQualification;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ILecturerQualificationService
{
    Task<PagedResult<LecturerQualificationDto>> GetAllAsync(
        LecturerQualificationQueryParams query,
        CancellationToken cancellationToken = default);

    Task<LecturerQualificationDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<LecturerQualificationDto> CreateAsync(
        CreateLecturerQualificationDto dto,
        CancellationToken cancellationToken = default);

    Task<LecturerQualificationDto?> UpdateAsync(
        int id,
        UpdateLecturerQualificationDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
