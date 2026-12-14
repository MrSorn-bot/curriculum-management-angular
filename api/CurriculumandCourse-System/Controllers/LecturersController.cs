using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Lecturer;
using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class LecturersController : ControllerBase
{
    private readonly ILecturerService _service;
    private readonly ILecturerMajorRoleService _roleService;

    public LecturersController(ILecturerService service, ILecturerMajorRoleService roleService)
    {
        _service = service;
        _roleService = roleService;
    }

    [HttpGet("/api/majors/{majorId:int}/lecturers")]
    public async Task<ActionResult<PagedResult<LecturerMajorRoleDto>>> GetByMajor(
        int majorId, [FromQuery] LecturerMajorRoleQueryParams query, CancellationToken cancellationToken)
    {
        query.MajorId = majorId;
        return Ok(await _roleService.GetAllAsync(query, includePrivate: true, cancellationToken));
    }

    [HttpPost("/api/majors/{majorId:int}/lecturers")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerMajorRoleDto>> AddExistingToMajor(
        int majorId, [FromBody] CreateLecturerMajorRoleDto dto, CancellationToken cancellationToken)
    {
        try
        {
            dto.MajorId = majorId;
            var created = await _roleService.CreateAsync(dto, cancellationToken);
            return Created($"/api/majors/{majorId}/lecturers/{created.LecturerId}", created);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (BusinessRuleException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPost("/api/majors/{majorId:int}/lecturers/new")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerDetailDto>> CreateForMajor(
        int majorId, [FromBody] CreateLecturerForMajorDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateForMajorAsync(majorId, dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.LecturerId }, created);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (BusinessRuleException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResult<LecturerDto>>> GetAll(
        [FromQuery] LecturerQueryParams query,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAllAsync(query, includePrivate: User.IsMember(), cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LecturerDetailDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var lecturer = await _service.GetDetailAsync(id, cancellationToken);
        return lecturer is null ? NotFound() : Ok(lecturer);
    }

    [HttpPost("aggregate")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerDetailDto>> CreateAggregate(
        [FromBody] SaveLecturerAggregateDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAggregateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.LecturerId }, created);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (BusinessRuleException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPut("{id:int}/aggregate")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerDetailDto>> UpdateAggregate(
        int id,
        [FromBody] SaveLecturerAggregateDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateAggregateAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (BusinessRuleException ex) { return Conflict(new { message = ex.Message }); }
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerDto>> Create(
        [FromBody] CreateLecturerDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _service.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(
                nameof(GetById),
                new { id = created.LecturerId },
                created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerDto>> Update(
        int id,
        [FromBody] UpdateLecturerDto dto,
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
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _service.DeleteAsync(id, cancellationToken)
                ? NoContent()
                : NotFound();
        }
        catch (BusinessRuleException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/image")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<LecturerDto>> UploadImage(
        int id,
        [FromForm] UploadLecturerImageDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UploadImageAsync(id, dto.File!, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}/image")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<LecturerDto>> DeleteImage(
        int id,
        CancellationToken cancellationToken)
    {
        var updated = await _service.DeleteImageAsync(id, cancellationToken);
        return updated is null ? NotFound() : Ok(updated);
    }
}
