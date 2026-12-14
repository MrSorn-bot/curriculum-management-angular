using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class LecturerMajorRolesController : ControllerBase
{
    private readonly ILecturerMajorRoleService _service;

    public LecturerMajorRolesController(ILecturerMajorRoleService service)
    {
        _service = service;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<LecturerMajorRoleDto>>> GetAll(
        [FromQuery] LecturerMajorRoleQueryParams query,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAllAsync(query, includePrivate: User.IsMember(), cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LecturerMajorRoleDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var role = await _service.GetByIdAsync(id, cancellationToken);
        return role is null ? NotFound() : Ok(role);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerMajorRoleDto>> Create(
        [FromBody] CreateLecturerMajorRoleDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = created.LecturerMajorRoleId },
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

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerMajorRoleDto>> Update(
        int id,
        [FromBody] UpdateLecturerMajorRoleDto dto,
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
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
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

    [HttpPut("{id:int}/reorder")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<IActionResult> Reorder(int id, [FromBody] ReorderRequest request, CancellationToken cancellationToken)
    {
        try { await _service.ReorderAsync(id, request, cancellationToken); return NoContent(); }
        catch (KeyNotFoundException) { return NotFound(); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
    }
}
