using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Report;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class ReportsController(IReportService service) : ControllerBase
{
    // ---- Paged report data ----

    [HttpGet("curriculums")]
    public async Task<ActionResult<PagedResult<CurriculumReportDto>>> Curriculums(
        [FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Ok(await service.GetCurriculumsAsync(q, ct));

    [HttpGet("courses")]
    public async Task<ActionResult<PagedResult<CourseReportDto>>> Courses(
        [FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Ok(await service.GetCoursesAsync(q, ct));

    [HttpGet("short-courses")]
    public async Task<ActionResult<PagedResult<ShortCourseReportDto>>> ShortCourses(
        [FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Ok(await service.GetShortCoursesAsync(q, ct));

    [HttpGet("curriculum-transfers")]
    public async Task<ActionResult<PagedResult<CurriculumTransferReportDto>>> CurriculumTransfers(
        [FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Ok(await service.GetCurriculumTransfersAsync(q, ct));

    [HttpGet("credit-transfers")]
    public async Task<ActionResult<PagedResult<CreditTransferReportDto>>> CreditTransfers(
        [FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Ok(await service.GetCreditTransfersAsync(q, ct));

    // ---- PDF exports (the title also names the downloaded file) ----

    [HttpGet("curriculums/pdf")]
    public Task<IActionResult> CurriculumPdf([FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Pdf("Curriculums", q, ct);

    [HttpGet("courses/pdf")]
    public Task<IActionResult> CoursePdf([FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Pdf("Courses", q, ct);

    [HttpGet("short-courses/pdf")]
    public Task<IActionResult> ShortCoursePdf([FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Pdf("Short courses", q, ct);

    [HttpGet("curriculum-transfers/pdf")]
    public Task<IActionResult> CurriculumTransferPdf([FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Pdf("Curriculum transfers", q, ct);

    [HttpGet("credit-transfers/pdf")]
    public Task<IActionResult> CreditTransferPdf([FromQuery] ReportQueryParams q, CancellationToken ct) =>
        Pdf("Credit transfers", q, ct);

    [HttpGet("majors/{majorId:int}/structure/pdf")]
    public async Task<IActionResult> MajorStructurePdf(int majorId, CancellationToken ct)
    {
        try
        {
            var bytes = await service.CreateMajorStructurePdfAsync(majorId, ct);
            return File(bytes, "application/pdf", $"major-{majorId}-curriculum-structure.pdf");
        }
        catch (KeyNotFoundException)
        {
            // A more specific message than the global 404.
            return NotFound(new { message = "ไม่พบสาขาวิชาที่ต้องการสร้างรายงาน" });
        }
    }

    private async Task<IActionResult> Pdf(string title, ReportQueryParams q, CancellationToken ct)
    {
        var bytes = await service.CreatePdfAsync(title, q, ct);
        var fileName = $"{title.ToLowerInvariant().Replace(' ', '-')}-report.pdf";
        return File(bytes, "application/pdf", fileName);
    }
}
