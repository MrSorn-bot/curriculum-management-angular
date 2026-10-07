using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ShortCourseTransfer;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController, Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class ShortCourseTransfersController : ControllerBase
{
    private readonly IShortCourseTransferService _service;
    public ShortCourseTransfersController(IShortCourseTransferService service) => _service = service;
    [HttpGet] public async Task<ActionResult<PagedResult<ShortCourseTransferDto>>> GetAll([FromQuery] ShortCourseTransferQueryParams q, CancellationToken ct) { try { return Ok(await _service.GetAllAsync(q, ct)); } catch (ArgumentException e) { return BadRequest(new { message = e.Message }); } }
    [HttpGet("sources")] public async Task<ActionResult<PagedResult<ShortCourseTransferSourceSummaryDto>>> GetSources([FromQuery] ShortCourseTransferSourceQueryParams q, CancellationToken ct) { try { return Ok(await _service.GetSourcesAsync(q, ct)); } catch (ArgumentException e) { return BadRequest(new { message = e.Message }); } }
    [HttpGet("{id:int}")] public async Task<ActionResult<ShortCourseTransferDto>> GetById(int id, CancellationToken ct) { var item = await _service.GetByIdAsync(id, ct); return item is null ? NotFound() : Ok(item); }
    [HttpPost, Authorize(Policy = AppPolicies.StaffOnly)] public async Task<ActionResult<ShortCourseTransferDto>> Create(CreateShortCourseTransferDto dto, CancellationToken ct) { try { var item = await _service.CreateAsync(dto, ct); return CreatedAtAction(nameof(GetById), new { id = item.ShortCourseTransferId }, item); } catch (ArgumentException e) { return BadRequest(new { message = e.Message }); } catch (InvalidOperationException e) { return Conflict(new { message = e.Message }); } }
    [HttpPut("{id:int}"), Authorize(Policy = AppPolicies.StaffOnly)] public async Task<ActionResult<ShortCourseTransferDto>> Update(int id, UpdateShortCourseTransferDto dto, CancellationToken ct) { try { var item = await _service.UpdateAsync(id, dto, ct); return item is null ? NotFound() : Ok(item); } catch (ArgumentException e) { return BadRequest(new { message = e.Message }); } catch (InvalidOperationException e) { return Conflict(new { message = e.Message }); } }
    [HttpDelete("{id:int}"), Authorize(Policy = AppPolicies.StaffOnly)] public async Task<IActionResult> Delete(int id, CancellationToken ct) => await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
    [HttpGet("target-course-options")]
    public async Task<ActionResult<IReadOnlyList<TargetCourseOptionDto>>> GetTargetCourseOptions([FromQuery] TargetCourseOptionQueryParams q, CancellationToken ct)
    { try { return Ok(await _service.GetTargetCourseOptionsAsync(q, ct)); } catch (ArgumentException e) { return BadRequest(new { message = e.Message }); } }

    [HttpPost("bulk")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<BulkCreateShortCourseTransferResultDto>> CreateBulk(BulkCreateShortCourseTransferDto dto, CancellationToken ct)
        => Ok(await _service.CreateBulkAsync(dto, ct));
}
