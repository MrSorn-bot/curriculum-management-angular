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
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<CurriculumTransferDto>>> GetAll(
        [FromQuery] CurriculumTransferQueryParams query,
        CancellationToken cancellationToken) =>
        Ok(await _service.GetAllAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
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
        catch (BusinessRuleException ex)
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
        catch (BusinessRuleException ex)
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
        try
        {
            var item = await _service.AddFilesAsync(id, dto.Files, cancellationToken);
            return item is null ? NotFound() : Ok(item);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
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

    [HttpGet("{id:int}/courses")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CurriculumTransferCourseDto>>> GetCoursePairs(
        int id,
        CancellationToken cancellationToken)
    {
        var items = await _service.GetCoursePairsAsync(id, cancellationToken);
        return items is null ? NotFound() : Ok(items);
    }

    [HttpGet("{id:int}/course-options")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CurriculumTransferCourseOptionsDto>> GetCourseOptions(
        int id,
        CancellationToken cancellationToken)
    {
        var options = await _service.GetCourseOptionsAsync(id, cancellationToken);
        return options is null ? NotFound() : Ok(options);
    }

    [HttpPost("{id:int}/courses")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<IReadOnlyList<CurriculumTransferCourseDto>>> AddCoursePair(
        int id,
        CreateCurriculumTransferCourseDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var items = await _service.AddCoursePairAsync(id, dto, cancellationToken);
            return items is null ? NotFound() : Ok(items);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/courses/bulk")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<IReadOnlyList<CurriculumTransferCourseDto>>> AddCoursePairs(
        int id,
        List<CreateCurriculumTransferCourseDto> dtos,
        CancellationToken cancellationToken)
    {
        try
        {
            var items = await _service.AddCoursePairsAsync(id, dtos, cancellationToken);
            return items is null ? NotFound() : Ok(items);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}/courses/{pairId:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> DeleteCoursePair(
        int id,
        int pairId,
        CancellationToken cancellationToken) =>
        await _service.DeleteCoursePairAsync(id, pairId, cancellationToken) ? NoContent() : NotFound();

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken) =>
        await _service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
