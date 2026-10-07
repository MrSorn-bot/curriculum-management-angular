using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CurriculumTransfer;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class CurriculumTransfersController : ControllerBase
{
    private readonly ICurriculumTransferService _service;

    public CurriculumTransfersController(ICurriculumTransferService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CurriculumTransferDto>>> GetAll(
        [FromQuery] CurriculumTransferQueryParams query,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CurriculumTransferDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var item = await _service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CurriculumTransferDto>> Create(
        CreateCurriculumTransferDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var item = await _service.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = item.CurriculumTransferId }, item);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CurriculumTransferDto>> Update(
        int id,
        UpdateCurriculumTransferDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var item = await _service.UpdateAsync(id, dto, cancellationToken);
            return item is null ? NotFound() : Ok(item);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<CurriculumTransferDto>> UploadFiles(
        int id,
        [FromForm] UploadDocumentFilesDto dto,
        CancellationToken cancellationToken)
    {
        var item = await _service.AddFilesAsync(id, dto.Files, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpDelete("{id:int}/files")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CurriculumTransferDto>> DeleteFile(
        int id,
        [FromQuery] string filePath,
        CancellationToken cancellationToken)
    {
        var item = await _service.DeleteFileAsync(id, filePath, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken) =>
        await _service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
