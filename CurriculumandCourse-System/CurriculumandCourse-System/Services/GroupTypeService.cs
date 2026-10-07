using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.GroupType;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.GroupType;
using CurriculumManagement.Models;
using CurriculumandCourse_System.Data;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class GroupTypeService : IGroupTypeService
{
    private readonly IGenericRepository<GroupType> _groupTypeRepository;
    private readonly IGenericRepository<ComponentType> _componentTypeRepository;
    private readonly IGenericRepository<ComponentGroup> _componentGroupRepository;
    private readonly ApplicationDbContext _db;

    public GroupTypeService(
        IGenericRepository<GroupType> groupTypeRepository,
        IGenericRepository<ComponentType> componentTypeRepository,
        IGenericRepository<ComponentGroup> componentGroupRepository, ApplicationDbContext db)
    {
        _groupTypeRepository = groupTypeRepository;
        _componentTypeRepository = componentTypeRepository;
        _componentGroupRepository = componentGroupRepository;
        _db = db;
    }

    public async Task<PagedResult<GroupTypeDto>> GetAllAsync(
        GroupTypeQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new GroupTypeListSpecification(query);

        var data = await _groupTypeRepository.ListAsync<GroupTypeDto>(
            spec,
            cancellationToken);

        var totalCount = await _groupTypeRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<GroupTypeDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<GroupTypeDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new GroupTypeByIdSpecification(id);

        return _groupTypeRepository.FirstOrDefaultAsync<GroupTypeDto>(
            spec,
            cancellationToken);
    }

    public async Task<GroupTypeDto> CreateAsync(
        CreateGroupTypeDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(
            dto.ComponentTypeId,
            dto.GroupTypeNameTh,
            0);

        await EnsureComponentTypeExistsAsync(
            dto.ComponentTypeId,
            cancellationToken);

        await EnsureDuplicateAvailableAsync(
            dto.ComponentTypeId,
            dto.GroupTypeNameTh.Trim(),
            0,
            null,
            cancellationToken);

        var entity = new GroupType
        {
            ComponentTypeId = dto.ComponentTypeId,
            GroupTypeNameTh = dto.GroupTypeNameTh.Trim(),
            SortOrder = await SortOrderManager.NextAsync(_db.GroupTypes.Where(x => x.ComponentTypeId == dto.ComponentTypeId), x => x.SortOrder, cancellationToken),
            IsCopyAllowed = dto.IsCopyAllowed,
            IsCore = dto.IsCore
        };

        await _groupTypeRepository.AddAsync(entity, cancellationToken);
        await _groupTypeRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.GroupTypeId, cancellationToken))!;
    }

    public async Task<GroupTypeDto?> UpdateAsync(
        int id,
        UpdateGroupTypeDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _groupTypeRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return null;

        ValidateDto(
            dto.ComponentTypeId,
            dto.GroupTypeNameTh,
            0);

        await EnsureComponentTypeExistsAsync(
            dto.ComponentTypeId,
            cancellationToken);

        await EnsureDuplicateAvailableAsync(
            dto.ComponentTypeId,
            dto.GroupTypeNameTh.Trim(),
            0,
            id,
            cancellationToken);

        entity.ComponentTypeId = dto.ComponentTypeId;
        entity.GroupTypeNameTh = dto.GroupTypeNameTh.Trim();
        entity.IsCopyAllowed = dto.IsCopyAllowed;
        entity.IsCore = dto.IsCore;

        _groupTypeRepository.Update(entity);
        await _groupTypeRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _groupTypeRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return false;

        var usageSpec = new ComponentGroupUsingGroupTypeSpecification(id);

        var usedByGroup = await _componentGroupRepository.FirstOrDefaultAsync(
            usageSpec,
            cancellationToken);

        if (usedByGroup is not null)
        {
            throw new InvalidOperationException(
                "ไม่สามารถลบประเภทกลุ่มวิชานี้ได้ เพราะมีกลุ่มวิชาในโครงสร้างหลักสูตรใช้งานอยู่");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var scope = _db.GroupTypes.Where(x => x.ComponentTypeId == entity.ComponentTypeId);
        _groupTypeRepository.Delete(entity);
        await _groupTypeRepository.SaveChangesAsync(cancellationToken);
        await SortOrderManager.NormalizeAfterDeleteAsync(_db, scope, x => x.SortOrder, (x, value) => x.SortOrder = value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    public async Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _db.GroupTypes.SingleOrDefaultAsync(x => x.GroupTypeId == id, cancellationToken) ?? throw new KeyNotFoundException();
        await SortOrderManager.ReorderAsync(_db, _db.GroupTypes.Where(x => x.ComponentTypeId == entity.ComponentTypeId), entity, x => x.SortOrder, (x, value) => x.SortOrder = value, request.NewOrder, cancellationToken);
    }

    private async Task EnsureComponentTypeExistsAsync(
        int componentTypeId,
        CancellationToken cancellationToken)
    {
        var componentType = await _componentTypeRepository.GetByIdAsync(
            componentTypeId,
            cancellationToken);

        if (componentType is null)
        {
            throw new InvalidOperationException(
                "ไม่พบหมวดวิชาที่ระบุ");
        }
    }

    private async Task EnsureDuplicateAvailableAsync(
        int componentTypeId,
        string groupTypeNameTh,
        int sortOrder,
        int? excludeGroupTypeId,
        CancellationToken cancellationToken)
    {
        var duplicateSpec = new GroupTypeDuplicateSpecification(
            componentTypeId,
            groupTypeNameTh,
            sortOrder,
            excludeGroupTypeId);

        var duplicate = await _groupTypeRepository.FirstOrDefaultAsync(
            duplicateSpec,
            cancellationToken);

        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                "ชื่อกลุ่มวิชาหรือลำดับนี้ถูกใช้งานแล้วในหมวดวิชานี้");
        }
    }

    private static void ValidateDto(
        int componentTypeId,
        string groupTypeNameTh,
        int sortOrder)
    {
        if (componentTypeId <= 0)
            throw new ArgumentException("ComponentTypeId is required.");

        if (string.IsNullOrWhiteSpace(groupTypeNameTh))
            throw new ArgumentException("GroupTypeNameTh is required.");

        if (sortOrder < 0)
            throw new ArgumentException("SortOrder cannot be negative.");
    }

    private static void NormalizeQuery(GroupTypeQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();
    }
}
