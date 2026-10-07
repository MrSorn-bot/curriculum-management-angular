using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.ComponentGroupSync;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SpecComponentGroup;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class ComponentGroupSyncService : IComponentGroupSyncService
{
    private const int DefaultMinCredits = 6;

    private readonly IGenericRepository<ComponentType> _componentTypeRepository;
    private readonly IGenericRepository<GroupType> _groupTypeRepository;
    private readonly IGenericRepository<Curriculum> _curriculumRepository;
    private readonly IGenericRepository<Major> _majorRepository;
    private readonly IGenericRepository<ComponentGroup> _componentGroupRepository;

    public ComponentGroupSyncService(
        IGenericRepository<ComponentType> componentTypeRepository,
        IGenericRepository<GroupType> groupTypeRepository,
        IGenericRepository<Curriculum> curriculumRepository,
        IGenericRepository<Major> majorRepository,
        IGenericRepository<ComponentGroup> componentGroupRepository)
    {
        _componentTypeRepository = componentTypeRepository;
        _groupTypeRepository = groupTypeRepository;
        _curriculumRepository = curriculumRepository;
        _majorRepository = majorRepository;
        _componentGroupRepository = componentGroupRepository;
    }

    public async Task<SyncComponentGroupPreviewDto> GetPreviewAsync(
        int componentTypeId,
        CancellationToken cancellationToken = default)
    {
        var source = await LoadComponentSourceAsync(componentTypeId, cancellationToken);
        var curriculums = await _curriculumRepository.ListAsync(
            new ActiveCurriculumsForSyncSpecification(),
            cancellationToken);
        var curriculumIds = curriculums.Select(x => x.CurriculumId).ToArray();
        IReadOnlyList<Major> majors = curriculumIds.Length == 0
            ? []
            : await _majorRepository.ListAsync(
                new MajorsForCurriculumsSyncSpecification(curriculumIds),
                cancellationToken);

        return new SyncComponentGroupPreviewDto
        {
            ComponentTypeId = source.ComponentType.ComponentTypeId,
            ComponentTypeNameTh = source.ComponentType.ComponentTypeNameTh,
            GroupTypes = source.GroupTypes.Select(groupType => new SyncGroupTypeDto
            {
                GroupTypeId = groupType.GroupTypeId,
                GroupTypeNameTh = groupType.GroupTypeNameTh,
                ComponentTypeId = groupType.ComponentTypeId,
                SortOrder = groupType.SortOrder
            }).ToList(),
            Curriculums = curriculums.Select(curriculum => new SyncCurriculumDto
            {
                CurriculumId = curriculum.CurriculumId,
                CurriculumCode = curriculum.CurriculumCode,
                CurriculumNameTh = curriculum.CurriculumNameTh,
                Majors = majors
                    .Where(major => major.CurriculumId == curriculum.CurriculumId)
                    .OrderBy(major => major.SortOrder)
                    .Select(major => new SyncMajorDto
                    {
                        MajorId = major.MajorId,
                        MajorNameTh = major.MajorNameTh,
                        CurriculumId = major.CurriculumId
                    }).ToList()
            }).ToList()
        };
    }

    public async Task<SyncComponentGroupResultDto> SyncAsync(
        SyncComponentGroupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var selectedMajorIds = request.MajorIds
            .Distinct()
            .ToArray();
        if (selectedMajorIds.Length == 0)
        {
            throw new ArgumentException("กรุณาเลือกสาขาที่ต้องการซิงก์");
        }

        var selectedGroups = request.GroupTypes
            .GroupBy(x => x.GroupTypeId)
            .Select(x => x.Last())
            .ToArray();
        if (selectedGroups.Length == 0)
            throw new ArgumentException("กรุณาเลือกกลุ่มวิชาอย่างน้อยหนึ่งกลุ่ม");
        if (selectedGroups.Any(x => x.GroupTypeId <= 0 || x.MinCredits < 0))
            throw new ArgumentException("ข้อมูลกลุ่มวิชาหรือหน่วยกิตขั้นต่ำไม่ถูกต้อง");
        var groupTypeIds = selectedGroups.Select(x => x.GroupTypeId).ToArray();
        var groupTypes = await _groupTypeRepository.ListAsync(
            new GroupTypesByIdsSyncSpecification(groupTypeIds), cancellationToken);
        if (groupTypes.Count != groupTypeIds.Length)
            throw new ArgumentException("พบกลุ่มวิชาบางรายการไม่อยู่ในระบบ");
        var creditsByGroupTypeId = selectedGroups.ToDictionary(x => x.GroupTypeId, x => x.MinCredits);
        var majors = await _majorRepository.ListAsync(
            new MajorsByIdsSyncSpecification(selectedMajorIds),
            cancellationToken);
        var majorsById = majors.ToDictionary(x => x.MajorId);
        var validMajorIds = selectedMajorIds.Where(majorsById.ContainsKey).ToArray();
        var result = new SyncComponentGroupResultDto();

        foreach (var invalidMajorId in selectedMajorIds.Where(id => !majorsById.ContainsKey(id)))
        {
            result.Errors.Add($"ไม่พบสาขา ID {invalidMajorId}");
        }

        if (validMajorIds.Length == 0)
        {
            return result;
        }

        var existingGroups = (await _componentGroupRepository.ListAsync(
            new ComponentGroupsForMajorsSyncSpecification(validMajorIds),
            cancellationToken)).ToList();
        var existingByPair = existingGroups
            .GroupBy(x => (x.MajorId, x.GroupTypeId))
            .ToDictionary(group => group.Key, group => group.First());
        var nextSortOrderByScope = existingGroups
            .GroupBy(x => (x.MajorId, x.GroupType.ComponentTypeId))
            .ToDictionary(group => group.Key, group => group.Max(x => x.SortOrder) + 1);

        foreach (var majorId in validMajorIds)
        {
            foreach (var groupType in groupTypes)
            {
                var key = (majorId, groupType.GroupTypeId);
                if (existingByPair.TryGetValue(key, out var existing))
                {
                    if (!request.OverwriteExisting)
                    {
                        result.SkippedCount++;
                        result.Messages.Add(
                            $"สาขา {majorsById[majorId].MajorNameTh}: มีกลุ่มวิชา {groupType.GroupTypeNameTh} อยู่แล้ว จึงข้ามรายการนี้");
                        continue;
                    }

                    existing.MinCredits = creditsByGroupTypeId[groupType.GroupTypeId];
                    _componentGroupRepository.Update(existing);
                    result.UpdatedCount++;
                    continue;
                }

                var scope = (majorId, groupType.ComponentTypeId);
                var assignedSortOrder = nextSortOrderByScope.TryGetValue(scope, out var nextAvailableSortOrder)
                    ? nextAvailableSortOrder
                    : 1;
                var componentGroup = new ComponentGroup
                {
                    MajorId = majorId,
                    GroupTypeId = groupType.GroupTypeId,
                    MinCredits = creditsByGroupTypeId[groupType.GroupTypeId],
                    SortOrder = assignedSortOrder
                };

                await _componentGroupRepository.AddAsync(componentGroup, cancellationToken);
                existingByPair[key] = componentGroup;
                nextSortOrderByScope[scope] = assignedSortOrder + 1;
                result.CreatedCount++;
            }
        }

        if (result.CreatedCount > 0 || result.UpdatedCount > 0)
        {
            try
            {
                await _componentGroupRepository.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                result.CreatedCount = 0;
                result.UpdatedCount = 0;
                result.Errors.Add("บันทึกข้อมูลการซิงก์ลงฐานข้อมูลไม่สำเร็จ");
            }
        }

        return result;
    }

    public async Task<SyncComponentGroupResultDto> SyncSelectedGroupsAsync(
        SyncSelectedGroupsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.CurriculumId <= 0 || await _curriculumRepository.GetByIdAsync(request.CurriculumId, cancellationToken) is null)
            throw new ArgumentException("ไม่พบหลักสูตรที่เลือก");
        var majorIds = request.MajorIds.Distinct().ToArray();
        if (majorIds.Length == 0) throw new ArgumentException("กรุณาเลือกสาขาอย่างน้อยหนึ่งสาขา");
        var majors = await _majorRepository.ListAsync(new MajorsByIdsSyncSpecification(majorIds), cancellationToken);
        if (majors.Count != majorIds.Length || majors.Any(x => x.CurriculumId != request.CurriculumId))
            throw new ArgumentException("พบสาขาที่ไม่ได้อยู่ภายใต้หลักสูตรที่เลือก");
        return await SyncAsync(new SyncComponentGroupRequestDto
        {
            MajorIds = majorIds.ToList(),
            GroupTypes = request.Items,
            OverwriteExisting = request.OverwriteExisting
        }, cancellationToken);
    }

    private async Task<ComponentSource> LoadComponentSourceAsync(
        int componentTypeId,
        CancellationToken cancellationToken)
    {
        if (componentTypeId <= 0)
        {
            throw new ArgumentException("กรุณาเลือกหมวดวิชา");
        }

        var componentType = await _componentTypeRepository.GetByIdAsync(
            componentTypeId,
            cancellationToken);
        if (componentType is null)
        {
            throw new ArgumentException("ไม่พบหมวดวิชาที่เลือก");
        }

        var groupTypes = await _groupTypeRepository.ListAsync(
            new GroupTypesForComponentTypeSyncSpecification(componentTypeId),
            cancellationToken);
        if (groupTypes.Count == 0)
        {
            throw new InvalidOperationException("หมวดวิชานี้ยังไม่มีกลุ่มวิชา");
        }

        return new ComponentSource(componentType, groupTypes);
    }

    private sealed record ComponentSource(
        ComponentType ComponentType,
        IReadOnlyList<GroupType> GroupTypes);
}
