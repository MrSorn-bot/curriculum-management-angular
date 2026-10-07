using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CurriculumTransfer;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface ICurriculumTransferService
{
    Task<PagedResult<CurriculumTransferDto>> GetAllAsync(
        CurriculumTransferQueryParams query,
        CancellationToken cancellationToken = default);

    Task<CurriculumTransferDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default);

    Task<CurriculumTransferDto> CreateAsync(
        CreateCurriculumTransferDto dto,
        CancellationToken cancellationToken = default);

    Task<CurriculumTransferDto?> UpdateAsync(
        int id,
        UpdateCurriculumTransferDto dto,
        CancellationToken cancellationToken = default);

    Task<CurriculumTransferDto?> AddFilesAsync(
        int id,
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken = default);

    Task<CurriculumTransferDto?> DeleteFileAsync(
        int id,
        string filePath,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default);
}
