using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Curriculum;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using CurriculumandCourse_System.Models.DTOs.Common;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class CurriculumsController : ControllerBase
{
    private readonly ICurriculumService _service;

    public CurriculumsController(ICurriculumService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<CurriculumDto>>> GetAll(
        [FromQuery] CurriculumQueryParams query,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAllAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CurriculumDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var curriculum = await _service.GetByIdAsync(id, cancellationToken);
        return curriculum is null ? NotFound() : Ok(curriculum);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CurriculumDto>> Create(
        [FromBody] CreateCurriculumDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.CurriculumId }, created);
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CurriculumDto>> Update(
        int id,
        [FromBody] UpdateCurriculumDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/tqf2-files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<CurriculumDto>> UploadTqf2File(
        int id,
        [FromForm] UploadDocumentFilesDto dto,
        CancellationToken cancellationToken)
    {
        if (dto.Files.Count != 1)
            return BadRequest(new { message = "มคอ.2 ของหลักสูตรแนบได้ 1 ไฟล์ (ไฟล์ใหม่จะแทนที่ไฟล์เดิม)" });

        try
        {
            var updated = await _service.SetTqf2FileAsync(id, dto.Files[0], cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}/tqf2-files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CurriculumDto>> DeleteTqf2File(
        int id,
        [FromQuery] string filePath,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.DeleteTqf2FileAsync(id, filePath, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        return await _service.DeleteAsync(id, cancellationToken)
            ? NoContent()
            : NotFound();
    }
}
