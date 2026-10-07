using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentType;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.ComponentType;
using CurriculumManagement.Models;
using CurriculumandCourse_System.Data;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class ComponentTypeService : IComponentTypeService
{
    private readonly IGenericRepository<ComponentType> _componentTypeRepository;
    private readonly IGenericRepository<GroupType> _groupTypeRepository;
    private readonly ApplicationDbContext _db;

    public ComponentTypeService(
        IGenericRepository<ComponentType> componentTypeRepository,
        IGenericRepository<GroupType> groupTypeRepository, ApplicationDbContext db)
    {
        _componentTypeRepository = componentTypeRepository;
        _groupTypeRepository = groupTypeRepository;
        _db = db;
    }

    public async Task<PagedResult<ComponentTypeDto>> GetAllAsync(
        ComponentTypeQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new ComponentTypeListSpecification(query);
        var data = await _componentTypeRepository.ListAsync<ComponentTypeDto>(
            spec,
            cancellationToken);

        var totalCount = await _componentTypeRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<ComponentTypeDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<ComponentTypeDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new ComponentTypeByIdSpecification(id);
        return _componentTypeRepository.FirstOrDefaultAsync<ComponentTypeDto>(
            spec,
            cancellationToken);
    }

    public async Task<ComponentTypeDto> CreateAsync(
        CreateComponentTypeDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(dto.ComponentTypeNameTh);

        var entity = new ComponentType
        {
            ComponentTypeNameTh = dto.ComponentTypeNameTh.Trim(),
            SortOrder = await SortOrderManager.NextAsync(_db.ComponentTypes, x => x.SortOrder, cancellationToken),
            IsCopyAllowed = dto.IsCopyAllowed,
            IsFreeElective = dto.IsFreeElective
        };

        await _componentTypeRepository.AddAsync(entity, cancellationToken);
        await _componentTypeRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.ComponentTypeId, cancellationToken))!;
    }

    public async Task<ComponentTypeDto?> UpdateAsync(
        int id,
        UpdateComponentTypeDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _componentTypeRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        ValidateDto(dto.ComponentTypeNameTh);

        entity.ComponentTypeNameTh = dto.ComponentTypeNameTh.Trim();
        entity.IsCopyAllowed = dto.IsCopyAllowed;
        entity.IsFreeElective = dto.IsFreeElective;

        _componentTypeRepository.Update(entity);
        await _componentTypeRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _componentTypeRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return false;

        var usageSpec = new GroupTypeUsingComponentTypeSpecification(id);
        var usedByComponent = await _groupTypeRepository.FirstOrDefaultAsync(
            usageSpec,
            cancellationToken);

        if (usedByComponent is not null)
        {
            throw new InvalidOperationException(
                "ไม่สามารถลบประเภทหมวดวิชานี้ได้ เพราะมีโครงสร้างหลักสูตรใช้งานอยู่");
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        _componentTypeRepository.Delete(entity);
        await _componentTypeRepository.SaveChangesAsync(cancellationToken);
        await SortOrderManager.NormalizeAfterDeleteAsync(_db, _db.ComponentTypes, x => x.SortOrder, (x, value) => x.SortOrder = value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _db.ComponentTypes.SingleOrDefaultAsync(x => x.ComponentTypeId == id, cancellationToken) ?? throw new KeyNotFoundException();
        await SortOrderManager.ReorderAsync(_db, _db.ComponentTypes, entity, x => x.SortOrder, (x, value) => x.SortOrder = value, request.NewOrder, cancellationToken);
    }

    private static void ValidateDto(string componentTypeNameTh)
    {
        if (string.IsNullOrWhiteSpace(componentTypeNameTh))
            throw new ArgumentException("ComponentTypeNameTh is required.");

    }

    private static void NormalizeQuery(ComponentTypeQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();
    }
}
