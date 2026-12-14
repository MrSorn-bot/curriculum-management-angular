using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Lecturer;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ILecturerService
{
    /// <param name="includePrivate">False for visitors: leaves out the contact details (email, phone), in the results and in the search.</param>
    Task<PagedResult<LecturerDto>> GetAllAsync(
        LecturerQueryParams query,
        bool includePrivate,
        CancellationToken cancellationToken = default);

    Task<LecturerDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<LecturerDetailDto?> GetDetailAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<LecturerDetailDto> CreateAggregateAsync(
        SaveLecturerAggregateDto dto,
        CancellationToken cancellationToken = default);

    Task<LecturerDetailDto?> UpdateAggregateAsync(
        int id,
        SaveLecturerAggregateDto dto,
        CancellationToken cancellationToken = default);

    Task<LecturerDto> CreateAsync(
        CreateLecturerDto dto,
        CancellationToken cancellationToken = default);

    Task<LecturerDetailDto> CreateForMajorAsync(
        int majorId,
        CreateLecturerForMajorDto dto,
        CancellationToken cancellationToken = default);

    Task<LecturerDto?> UpdateAsync(
        int id,
        UpdateLecturerDto dto,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<LecturerDto?> UploadImageAsync(
        int id,
        IFormFile file,
        CancellationToken cancellationToken = default);

    Task<LecturerDto?> DeleteImageAsync(
        int id,
        CancellationToken cancellationToken = default);
}
