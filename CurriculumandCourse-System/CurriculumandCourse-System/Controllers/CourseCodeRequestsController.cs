using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CourseCodeRequestsController : ControllerBase
{
    private readonly ICourseCodeRequestService _service;

    public CourseCodeRequestsController(ICourseCodeRequestService service) => _service = service;

    [HttpGet]
    [Authorize(Policy = AppPolicies.ReadOnly)]
    public async Task<ActionResult<PagedResult<CourseCodeRequestDto>>> GetAll(
        [FromQuery] CourseCodeRequestQueryParams query,
        CancellationToken cancellationToken)
        => Ok(await _service.GetAllAsync(query, cancellationToken));

    [HttpGet("curriculum-usages")]
    [Authorize(Policy = AppPolicies.ReadOnly)]
    public async Task<ActionResult<IReadOnlyList<CourseCurriculumUsageDto>>> GetCurriculumUsages(
        [FromQuery] int? courseId,
        CancellationToken cancellationToken)
        => Ok(await _service.GetCurriculumUsagesAsync(courseId, cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Policy = AppPolicies.ReadOnly)]
    public async Task<ActionResult<CourseCodeRequestDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var item = await _service.GetByIdAsync(id, cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CourseCodeRequestDto>> Create(
        [FromBody] CreateCourseCodeRequestDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.CourseCodeRequestId }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CourseCodeRequestDto>> Update(
        int id,
        [FromBody] UpdateCourseCodeRequestDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => await _service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
