using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.MajorMaster;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace CurriculumandCourse_System.Controllers;
[ApiController, Route("api/[controller]"), Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class MajorMastersController(IMajorMasterService service) : ControllerBase
{
    [HttpGet] public Task<PagedResult<MajorMasterDto>> GetAll([FromQuery] MajorMasterQueryParams q, CancellationToken ct) => service.GetAllAsync(q, ct);
    [HttpGet("{id:int}")] public async Task<ActionResult<MajorMasterDto>> Get(int id, CancellationToken ct) => (await service.GetByIdAsync(id, ct)) is { } x ? Ok(x) : NotFound();
    [HttpPost, Authorize(Policy = AppPolicies.StaffOnly)] public async Task<ActionResult<MajorMasterDto>> Create(SaveMajorMasterDto dto, CancellationToken ct) { try { var x = await service.CreateAsync(dto, ct); return CreatedAtAction(nameof(Get), new { id = x.MajorMasterId }, x); } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return BadRequest(new { message = e.Message }); } }
    [HttpPut("{id:int}"), Authorize(Policy = AppPolicies.StaffOnly)] public async Task<ActionResult<MajorMasterDto>> Update(int id, SaveMajorMasterDto dto, CancellationToken ct) { try { return (await service.UpdateAsync(id, dto, ct)) is { } x ? Ok(x) : NotFound(); } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return BadRequest(new { message = e.Message }); } }
    [HttpDelete("{id:int}"), Authorize(Policy = AppPolicies.StaffOnly)] public async Task<IActionResult> Delete(int id, CancellationToken ct) { try { return await service.DeleteAsync(id, ct) ? NoContent() : NotFound(); } catch (InvalidOperationException e) { return Conflict(new { message = e.Message }); } }
}
