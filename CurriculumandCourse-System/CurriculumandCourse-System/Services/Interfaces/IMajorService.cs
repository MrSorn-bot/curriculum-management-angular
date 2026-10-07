using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Major;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IMajorService
{
    Task<PagedResult<MajorDto>> GetAllAsync(
        MajorQueryParams query,
        CancellationToken cancellationToken = default);

    Task<MajorDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<MajorDto> CreateAsync(
        CreateMajorDto dto,
        CancellationToken cancellationToken = default);

    Task<MajorDto?> UpdateAsync(
        int id,
        UpdateMajorDto dto,
        CancellationToken cancellationToken = default);

    Task<MajorDto?> AddCareerFilesAsync(
        int id,
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken = default);

    Task<MajorDto?> AddTqf2FilesAsync(
        int id,
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken = default);

    Task<MajorDto?> DeleteCareerFileAsync(
        int id,
        string filePath,
        CancellationToken cancellationToken = default);

    Task<MajorDto?> DeleteTqf2FileAsync(
        int id,
        string filePath,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task ReorderAsync(
        int id,
        ReorderRequest request,
        CancellationToken cancellationToken = default);
}
