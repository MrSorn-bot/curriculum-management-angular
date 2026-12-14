using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CourseCategory;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

// ArgumentException (400) and BusinessRuleException (409) are mapped by the global
// exception handler in Program.cs; only responses that differ from it are caught here.
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class CourseCategoriesController(ICourseCategoryService service) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public Task<PagedResult<CourseCategoryDto>> GetAll(
        [FromQuery] CourseCategoryQueryParams q,
        CancellationToken ct) =>
        service.GetAllAsync(q, ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CourseCategoryDto>> Get(int id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct) is { } category ? Ok(category) : NotFound();

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CourseCategoryDto>> Create(SaveCourseCategoryDto dto, CancellationToken ct)
    {
        try
        {
            var created = await service.CreateAsync(dto, ct);
            return CreatedAtAction(nameof(Get), new { id = created.CourseCategoryId }, created);
        }
        catch (BusinessRuleException e)
        {
            // This endpoint has always answered duplicates with 400, not the global 409.
            return BadRequest(new { message = e.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CourseCategoryDto>> Update(int id, SaveCourseCategoryDto dto, CancellationToken ct)
    {
        try
        {
            return await service.UpdateAsync(id, dto, ct) is { } updated ? Ok(updated) : NotFound();
        }
        catch (BusinessRuleException e)
        {
            // Kept as 400 for existing clients (see Create).
            return BadRequest(new { message = e.Message });
        }
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await service.DeleteAsync(id, ct) ? NoContent() : NotFound();

    [HttpPut("{id:int}/reorder")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Reorder(int id, ReorderRequest request, CancellationToken ct)
    {
        try
        {
            await service.ReorderAsync(id, request, ct);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }
}
