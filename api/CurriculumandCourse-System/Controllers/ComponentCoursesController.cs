using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentCourse;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class ComponentCoursesController : ControllerBase
{
    private readonly IComponentCourseService _service;

    public ComponentCoursesController(IComponentCourseService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<ComponentCourseDto>>> GetAll(
        [FromQuery] ComponentCourseQueryParams query,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAllAsync(query, cancellationToken));
    }

    [HttpGet("{componentGroupId:int}/{courseId:int}")]
    public async Task<ActionResult<ComponentCourseDto>> GetByKey(
        int componentGroupId,
        int courseId,
        CancellationToken cancellationToken)
    {
        var item = await _service.GetByKeyAsync(
            componentGroupId,
            courseId,
            cancellationToken);

        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<ComponentCourseDto>> Create(
        [FromBody] CreateComponentCourseDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAsync(dto, cancellationToken);

            return CreatedAtAction(
                nameof(GetByKey),
                new
                {
                    componentGroupId = created.ComponentGroupId,
                    courseId = created.CourseId
                },
                created);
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

    [HttpDelete("{componentGroupId:int}/{courseId:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Delete(
        int componentGroupId,
        int courseId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _service.DeleteAsync(
                componentGroupId,
                courseId,
                cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
