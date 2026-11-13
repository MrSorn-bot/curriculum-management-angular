using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Report;
namespace CurriculumandCourse_System.Services.Interfaces;
public interface IReportService
{
    Task<PagedResult<CurriculumReportDto>> GetCurriculumsAsync(ReportQueryParams query, CancellationToken ct = default);
    Task<PagedResult<CourseReportDto>> GetCoursesAsync(ReportQueryParams query, CancellationToken ct = default);
    Task<PagedResult<ShortCourseReportDto>> GetShortCoursesAsync(ReportQueryParams query, CancellationToken ct = default);
    Task<PagedResult<CurriculumTransferReportDto>> GetCurriculumTransfersAsync(ReportQueryParams query, CancellationToken ct = default);
    Task<PagedResult<CreditTransferReportDto>> GetCreditTransfersAsync(ReportQueryParams query, CancellationToken ct = default);
    Task<byte[]> CreatePdfAsync(string title, ReportQueryParams query, CancellationToken ct = default);
    Task<byte[]> CreateMajorStructurePdfAsync(int majorId, CancellationToken ct = default);
}
