using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ShortCourseTransfer;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IShortCourseTransferService
{
    Task<PagedResult<ShortCourseTransferDto>> GetAllAsync(ShortCourseTransferQueryParams query, CancellationToken cancellationToken = default);
    Task<PagedResult<ShortCourseTransferSourceSummaryDto>> GetSourcesAsync(ShortCourseTransferSourceQueryParams query, CancellationToken cancellationToken = default);
    Task<ShortCourseTransferDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ShortCourseTransferDto> CreateAsync(CreateShortCourseTransferDto dto, CancellationToken cancellationToken = default);
    Task<ShortCourseTransferDto?> UpdateAsync(int id, UpdateShortCourseTransferDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TargetCourseOptionDto>> GetTargetCourseOptionsAsync(TargetCourseOptionQueryParams query, CancellationToken cancellationToken = default);
    Task<BulkCreateShortCourseTransferResultDto> CreateBulkAsync(BulkCreateShortCourseTransferDto dto, CancellationToken cancellationToken = default);
}
