using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentGroup;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SpecComponentGroup;
using CurriculumManagement.Models;
using CurriculumandCourse_System.Data;
using Microsoft.EntityFrameworkCore;
namespace CurriculumandCourse_System.Services;

public sealed class ComponentGroupService : IComponentGroupService
{
    private readonly IGenericRepository<ComponentGroup> _componentGroupRepository;
    private readonly IGenericRepository<Major> _majorRepository;
    private readonly IGenericRepository<GroupType> _groupTypeRepository;
    private readonly IGenericRepository<ComponentCourse> _componentCourseRepository;
    private readonly ApplicationDbContext _db;

    public ComponentGroupService(
        IGenericRepository<ComponentGroup> componentGroupRepository,
        IGenericRepository<Major> majorRepository,
        IGenericRepository<GroupType> groupTypeRepository,
        IGenericRepository<ComponentCourse> componentCourseRepository,
        ApplicationDbContext db)
    {
        _componentGroupRepository = componentGroupRepository;
        _majorRepository = majorRepository;
        _groupTypeRepository = groupTypeRepository;
        _componentCourseRepository = componentCourseRepository;
        _db = db;
    }

    public async Task<PagedResult<ComponentGroupDto>> GetAllAsync(
        ComponentGroupQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new ComponentGroupListSpecification(query);
        var data = await _componentGroupRepository.ListAsync<ComponentGroupDto>(
            spec,
            cancellationToken);

        var totalCount = await _componentGroupRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<ComponentGroupDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<ComponentGroupDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new ComponentGroupByIdSpecification(id);
        return _componentGroupRepository.FirstOrDefaultAsync<ComponentGroupDto>(
            spec,
            cancellationToken);
    }

    public async Task<ComponentGroupDto> CreateAsync(
        CreateComponentGroupDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(
            dto.MajorId,
            dto.GroupTypeId,
            dto.MinCredits,
            0);

        await EnsureReferencesExistAsync(
            dto.MajorId,
            dto.GroupTypeId,
            cancellationToken);
        await EnsureNoDuplicateAsync(dto.MajorId, dto.GroupTypeId, null, cancellationToken);

        var entity = new ComponentGroup
        {
            MajorId = dto.MajorId,
            GroupTypeId = dto.GroupTypeId,
            MinCredits = dto.MinCredits,
            SortOrder = await NextSortOrderAsync(dto.MajorId, dto.GroupTypeId, cancellationToken)
        };

        await _componentGroupRepository.AddAsync(entity, cancellationToken);
        await _componentGroupRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.ComponentGroupId, cancellationToken))!;
    }

    public async Task<IReadOnlyList<ComponentGroupDto>> CreateRangeAsync(
        IEnumerable<CreateComponentGroupDto> dtos,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dtos);

        var requests = dtos.ToList();
        if (requests.Count == 0)
            throw new ArgumentException("At least one component group is required.", nameof(dtos));

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var created = new List<ComponentGroupDto>(requests.Count);

        foreach (var request in requests)
        {
            cancellationToken.ThrowIfCancellationRequested();
            created.Add(await CreateAsync(request, cancellationToken));
        }

        await transaction.CommitAsync(cancellationToken);
        return created;
    }

    public async Task<ComponentGroupDto?> UpdateAsync(
        int id,
        UpdateComponentGroupDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _componentGroupRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        ValidateDto(
            dto.MajorId,
            dto.GroupTypeId,
            dto.MinCredits,
            0);

        await EnsureReferencesExistAsync(
            dto.MajorId,
            dto.GroupTypeId,
            cancellationToken);
        await EnsureNoDuplicateAsync(dto.MajorId, dto.GroupTypeId, id, cancellationToken);

        entity.MajorId = dto.MajorId;
        entity.GroupTypeId = dto.GroupTypeId;
        entity.MinCredits = dto.MinCredits;

        _componentGroupRepository.Update(entity);
        await _componentGroupRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _componentGroupRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return false;

        var usageSpec = new ComponentCourseUsingGroupSpecification(id);
        var usedByCourse = await _componentCourseRepository.FirstOrDefaultAsync(
            usageSpec,
            cancellationToken);

        if (usedByCourse is not null)
        {
            throw new InvalidOperationException(
                "ไม่สามารถลบกลุ่มวิชานี้ได้ เพราะมีรายวิชาในโครงสร้างใช้งานอยู่");
        }

        if (await _db.ShortCourseTransfers.AnyAsync(x => x.ComponentGroupId == id, cancellationToken))
        {
            throw new InvalidOperationException(
                "ไม่สามารถลบกลุ่มวิชานี้ได้ เพราะมีการเทียบโอนหลักสูตรระยะสั้นที่ใช้กลุ่มวิชานี้อยู่");
        }

        var componentTypeId = await _db.GroupTypes.Where(x => x.GroupTypeId == entity.GroupTypeId).Select(x => x.ComponentTypeId).SingleAsync(cancellationToken);
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        _componentGroupRepository.Delete(entity);
        await _componentGroupRepository.SaveChangesAsync(cancellationToken);
        await SortOrderManager.NormalizeAfterDeleteAsync(_db, ComponentTypeScope(entity.MajorId, componentTypeId), x => x.SortOrder, (x, value) => x.SortOrder = value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _db.ComponentGroups.SingleOrDefaultAsync(x => x.ComponentGroupId == id, cancellationToken) ?? throw new KeyNotFoundException();
        var componentTypeId = await _db.GroupTypes.Where(x => x.GroupTypeId == entity.GroupTypeId).Select(x => x.ComponentTypeId).SingleAsync(cancellationToken);
        await SortOrderManager.ReorderAsync(_db, ComponentTypeScope(entity.MajorId, componentTypeId), entity, x => x.SortOrder, (x, value) => x.SortOrder = value, request.NewOrder, cancellationToken);
    }

    private IQueryable<ComponentGroup> ComponentTypeScope(int majorId, int componentTypeId) => _db.ComponentGroups.Where(x => x.MajorId == majorId && x.GroupType.ComponentTypeId == componentTypeId);
    private Task<int> NextSortOrderAsync(int majorId, int groupTypeId, CancellationToken ct) => _db.GroupTypes.Where(x => x.GroupTypeId == groupTypeId).Select(x => x.ComponentTypeId).SingleAsync(ct).ContinueWith(async task => await SortOrderManager.NextAsync(ComponentTypeScope(majorId, task.Result), x => x.SortOrder, ct), ct).Unwrap();

    private async Task EnsureReferencesExistAsync(
        int majorId,
        int groupTypeId,
        CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(
            majorId,
            cancellationToken);

        if (major is null)
            throw new ArgumentException(
                $"MajorId '{majorId}' does not exist.");

        var groupType = await _groupTypeRepository.GetByIdAsync(
            groupTypeId,
            cancellationToken);

        if (groupType is null)
            throw new ArgumentException(
                $"GroupTypeId '{groupTypeId}' does not exist.");
    }

    private static void ValidateDto(
        int majorId,
        int groupTypeId,
        int minCredits,
        int sortOrder)
    {
        if (majorId <= 0)
            throw new ArgumentException("MajorId must be greater than 0.");

        if (groupTypeId <= 0)
            throw new ArgumentException("GroupTypeId must be greater than 0.");

        if (minCredits < 0)
            throw new ArgumentException("MinCredits cannot be negative.");

        if (sortOrder < 0)
            throw new ArgumentException("SortOrder cannot be negative.");
    }

    private async Task EnsureNoDuplicateAsync(int majorId, int groupTypeId, int? excludeId, CancellationToken cancellationToken)
    {
        var existing = await _componentGroupRepository.FirstOrDefaultAsync(
            new ComponentGroupByMajorAndGroupTypeSpecification(majorId, groupTypeId, excludeId), cancellationToken);
        if (existing is not null)
            throw new ArgumentException("มีหมวด/กลุ่มวิชานี้อยู่ในสาขาที่เลือกแล้ว");
    }

    private static void NormalizeQuery(ComponentGroupQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();
    }
}
