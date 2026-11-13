using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentGroup;
using CurriculumandCourse_System.Models.DTOs.ComponentGroupSync;
using CurriculumandCourse_System.Models.DTOs.ComponentGroupCopy;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = AppPolicies.ReadOnly)]
public sealed class ComponentGroupsController : ControllerBase
{
    private readonly IComponentGroupService _service;
    private readonly IComponentGroupSyncService _syncService;
    private readonly IComponentGroupCopyService _copyService;
    private readonly ILogger<ComponentGroupsController> _logger;

    public ComponentGroupsController(
        IComponentGroupService service,
        IComponentGroupSyncService syncService,
        IComponentGroupCopyService copyService,
        ILogger<ComponentGroupsController> logger)
    {
        _service = service;
        _syncService = syncService;
        _copyService = copyService;
        _logger = logger;
    }

    [HttpGet("copy-preview")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<StructureCopyPreviewDto>> GetCopyPreview(
        [FromQuery] int targetMajorId,
        CancellationToken cancellationToken)
    {
        try { return Ok(await _copyService.GetPreviewAsync(targetMajorId, cancellationToken)); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("copy-structure")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<CopyStructureResultDto>> CopyStructure(
        [FromBody] CopyStructureRequestDto request,
        CancellationToken cancellationToken)
    {
        try { return Ok(await _copyService.CopyAsync(request, cancellationToken)); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("sync-preview")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<SyncComponentGroupPreviewDto>> GetSyncPreview(
        [FromQuery] int componentTypeId,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _syncService.GetPreviewAsync(
                componentTypeId,
                cancellationToken));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("sync")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<SyncComponentGroupResultDto>> Sync(
        [FromBody] SyncComponentGroupRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _syncService.SyncAsync(request, cancellationToken));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("sync-selected-groups")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<SyncComponentGroupResultDto>> SyncSelectedGroups(
        [FromBody] SyncSelectedGroupsRequestDto request,
        CancellationToken cancellationToken)
    {
        try { return Ok(await _syncService.SyncSelectedGroupsAsync(request, cancellationToken)); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ComponentGroupDto>>> GetAll(
        [FromQuery] ComponentGroupQueryParams query,
        CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAllAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ComponentGroupDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var group = await _service.GetByIdAsync(id, cancellationToken);
        return group is null ? NotFound() : Ok(group);
    }

    [HttpPost]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<ComponentGroupDto>> Create(
        [FromBody] CreateComponentGroupDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Creating component group for MajorId {MajorId}, GroupTypeId {GroupTypeId}, MinCredits {MinCredits}",
                dto.MajorId,
                dto.GroupTypeId,
                dto.MinCredits);

            var created = await _service.CreateAsync(dto, cancellationToken);
            _logger.LogInformation(
                "Created component group {ComponentGroupId} for MajorId {MajorId}, GroupTypeId {GroupTypeId}",
                created.ComponentGroupId,
                created.MajorId,
                created.GroupTypeId);

            return CreatedAtAction(
                nameof(GetById),
                new { id = created.ComponentGroupId },
                created);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            _logger.LogWarning(
                ex,
                "Failed to create component group for MajorId {MajorId}, GroupTypeId {GroupTypeId}",
                dto.MajorId,
                dto.GroupTypeId);

            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("batch")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<IReadOnlyList<ComponentGroupDto>>> CreateBatch(
        [FromBody] List<CreateComponentGroupDto> dtos,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation(
                "Creating component group batch with {Count} entries. MajorIds {MajorIds}, GroupTypeIds {GroupTypeIds}",
                dtos.Count,
                dtos.Select(dto => dto.MajorId).Distinct().ToArray(),
                dtos.Select(dto => dto.GroupTypeId).ToArray());

            var created = await _service.CreateRangeAsync(dtos, cancellationToken);
            _logger.LogInformation(
                "Created component group batch with {Count} entries. ComponentGroupIds {ComponentGroupIds}",
                created.Count,
                created.Select(dto => dto.ComponentGroupId).ToArray());

            return Ok(created);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            _logger.LogWarning(
                ex,
                "Failed to create component group batch with {Count} entries. MajorIds {MajorIds}, GroupTypeIds {GroupTypeIds}",
                dtos.Count,
                dtos.Select(dto => dto.MajorId).Distinct().ToArray(),
                dtos.Select(dto => dto.GroupTypeId).ToArray());

            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AppPolicies.StaffOnly)]
    public async Task<ActionResult<ComponentGroupDto>> Update(
        int id,
        [FromBody] UpdateComponentGroupDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var updated = await _service.UpdateAsync(id, dto, cancellationToken);
            return updated is null ? NotFound() : Ok(updated);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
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
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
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
