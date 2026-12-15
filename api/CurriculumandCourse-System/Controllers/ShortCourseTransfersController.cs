using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ShortCourseTransfer;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

// ArgumentException (400) and BusinessRuleException (409) are mapped by the global
// exception handler in Program.cs, with the same { message } body as before.
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class ShortCourseTransfersController(IShortCourseTransferService service) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<ShortCourseTransferDto>>> GetAll(
        [FromQuery] ShortCourseTransferQueryParams q,
        CancellationToken ct) =>
        Ok(await service.GetAllAsync(q, ct));

    [HttpGet("sources")]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<ShortCourseTransferSourceSummaryDto>>> GetSources(
        [FromQuery] ShortCourseTransferSourceQueryParams q,
        CancellationToken ct) =>
        Ok(await service.GetSourcesAsync(q, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ShortCourseTransferDto>> GetById(int id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct) is { } item ? Ok(item) : NotFound();

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<ShortCourseTransferDto>> Create(CreateShortCourseTransferDto dto, CancellationToken ct)
    {
        var created = await service.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.ShortCourseTransferId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<ShortCourseTransferDto>> Update(int id, UpdateShortCourseTransferDto dto, CancellationToken ct) =>
        await service.UpdateAsync(id, dto, ct) is { } updated ? Ok(updated) : NotFound();

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();

    [HttpGet("target-course-options")]
    public async Task<ActionResult<IReadOnlyList<TargetCourseOptionDto>>> GetTargetCourseOptions(
        [FromQuery] TargetCourseOptionQueryParams q,
        CancellationToken ct) =>
        Ok(await service.GetTargetCourseOptionsAsync(q, ct));

    [HttpPost("bulk")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<BulkCreateShortCourseTransferResultDto>> CreateBulk(
        BulkCreateShortCourseTransferDto dto,
        CancellationToken ct) =>
        Ok(await service.CreateBulkAsync(dto, ct));
}
