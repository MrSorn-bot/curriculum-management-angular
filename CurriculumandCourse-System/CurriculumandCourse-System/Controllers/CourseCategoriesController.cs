using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CourseCategory;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CurriculumandCourse_System.Controllers;
[ApiController, Route("api/[controller]"), Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class CourseCategoriesController(ICourseCategoryService service) : ControllerBase
{
    [HttpGet] public Task<PagedResult<CourseCategoryDto>> GetAll([FromQuery] CourseCategoryQueryParams q, CancellationToken ct) => service.GetAllAsync(q, ct);
    [HttpGet("{id:int}")] public async Task<ActionResult<CourseCategoryDto>> Get(int id, CancellationToken ct) => (await service.GetByIdAsync(id, ct)) is { } x ? Ok(x) : NotFound();
    [HttpPost, Authorize(Policy = AppPolicies.StaffOnly)] public async Task<ActionResult<CourseCategoryDto>> Create(SaveCourseCategoryDto dto, CancellationToken ct) { try { var x = await service.CreateAsync(dto, ct); return CreatedAtAction(nameof(Get), new { id = x.CourseCategoryId }, x); } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return BadRequest(new { message = e.Message }); } }
    [HttpPut("{id:int}"), Authorize(Policy = AppPolicies.StaffOnly)] public async Task<ActionResult<CourseCategoryDto>> Update(int id, SaveCourseCategoryDto dto, CancellationToken ct) { try { return (await service.UpdateAsync(id, dto, ct)) is { } x ? Ok(x) : NotFound(); } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return BadRequest(new { message = e.Message }); } }
    [HttpDelete("{id:int}"), Authorize(Policy = AppPolicies.StaffOnly)] public async Task<IActionResult> Delete(int id, CancellationToken ct) { try { return await service.DeleteAsync(id, ct) ? NoContent() : NotFound(); } catch (InvalidOperationException e) { return Conflict(new { message = e.Message }); } }
    [HttpPut("{id:int}/reorder"), Authorize(Policy = AppPolicies.StaffOnly)] public async Task<IActionResult> Reorder(int id, ReorderRequest request, CancellationToken ct) { try { await service.ReorderAsync(id, request, ct); return NoContent(); } catch (KeyNotFoundException) { return NotFound(); } catch (ArgumentException e) { return BadRequest(new { message = e.Message }); } }
}
