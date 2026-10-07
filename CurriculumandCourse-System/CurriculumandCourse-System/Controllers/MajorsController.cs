using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Major;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class MajorsController : ControllerBase
{
    private readonly IMajorService _service;

    public MajorsController(IMajorService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<MajorDto>>> GetAll(
        [FromQuery] MajorQueryParams query,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetAllAsync(query, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MajorDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var major = await _service.GetByIdAsync(id, cancellationToken);
        return major is null ? NotFound() : Ok(major);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<MajorDto>> Create(
        [FromBody] CreateMajorDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.MajorId }, created);
        }
        catch (InvalidOperationException ex)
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
    public async Task<ActionResult<MajorDto>> Update(
        int id,
        [FromBody] UpdateMajorDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }


    [HttpPost("{id:int}/career-files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<MajorDto>> UploadCareerFiles(
        int id,
        [FromForm] UploadDocumentFilesDto dto,
        CancellationToken cancellationToken)
    {
        var updated = await _service.AddCareerFilesAsync(id, dto.Files, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPost("{id:int}/tqf2-files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<MajorDto>> UploadTqf2Files(
        int id,
        [FromForm] UploadDocumentFilesDto dto,
        CancellationToken cancellationToken)
    {
        var updated = await _service.AddTqf2FilesAsync(id, dto.Files, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}/career-files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<MajorDto>> DeleteCareerFile(
        int id,
        [FromQuery] string filePath,
        CancellationToken cancellationToken)
    {
        var updated = await _service.DeleteCareerFileAsync(id, filePath, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}/tqf2-files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<MajorDto>> DeleteTqf2File(
        int id,
        [FromQuery] string filePath,
        CancellationToken cancellationToken)
    {
        var updated = await _service.DeleteTqf2FileAsync(id, filePath, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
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

    [HttpPut("{id:int}/reorder")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Reorder(int id, [FromBody] ReorderRequest request, CancellationToken cancellationToken)
    {
        try { await _service.ReorderAsync(id, request, cancellationToken); return NoContent(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
