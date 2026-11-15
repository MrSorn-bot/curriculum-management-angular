using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.ComponentGroupCopy;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

/// <summary>Copies eligible groups and their course relationships while retaining GroupType and Course master IDs.</summary>
public sealed class ComponentGroupCopyService : IComponentGroupCopyService
{
    private readonly ApplicationDbContext _db;
    public ComponentGroupCopyService(ApplicationDbContext db) => _db = db;

    public async Task<StructureCopyPreviewDto> GetPreviewAsync(int targetMajorId, CancellationToken ct = default)
    {
        var target = await MajorAsync(targetMajorId, ct);
        var targetGroups = await _db.ComponentGroups.AsNoTracking()
            .Where(x => x.MajorId == target.MajorId)
            .Include(x => x.GroupType)
            .Include(x => x.ComponentCourses)
            .ToListAsync(ct);
        var targetCourseOwners = TargetCourseOwners(targetGroups);

        var majors = await _db.Majors.AsNoTracking()
            .Where(x => x.MajorId != target.MajorId && x.CurriculumId == target.CurriculumId)
            .Include(x => x.ComponentGroups).ThenInclude(x => x.GroupType).ThenInclude(x => x.ComponentType)
            .Include(x => x.ComponentGroups).ThenInclude(x => x.ComponentCourses).ThenInclude(x => x.Course)
            .AsSplitQuery()
            .OrderBy(x => x.MajorNameTh).ToListAsync(ct);

        var sources = majors.Select(source =>
        {
            var groups = source.ComponentGroups
                .Where(CopyGroupPermission.CanCopyGroup)
                .OrderBy(x => x.SortOrder)
                .Select(g => ToCandidate(g, targetGroups, targetCourseOwners))
                .ToList();

            return new StructureCopySourceDto
            {
                MajorId = source.MajorId,
                MajorNameTh = source.MajorNameTh,
                GroupCount = groups.Count,
                CourseCount = groups.Sum(x => x.CourseCount),
                Groups = groups
            };
        }).Where(x => x.Groups.Count != 0).ToList();

        return new StructureCopyPreviewDto
        {
            TargetMajorId = target.MajorId,
            TargetMajorNameTh = target.MajorNameTh,
            CurriculumId = target.CurriculumId,
            Sources = sources
        };
    }

    public async Task<CopyStructureResultDto> CopyAsync(CopyStructureRequestDto request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.GroupTypeId < 0) throw new ArgumentException("กรุณาเลือกกลุ่มวิชาที่ต้องการคัดลอก");

        var source = await MajorAsync(request.SourceMajorId, ct);
        var target = await MajorAsync(request.TargetMajorId, ct);
        if (source.MajorId == target.MajorId || source.CurriculumId != target.CurriculumId)
            throw new ArgumentException("การคัดลอกต้องเลือกวิชาเอกอื่นในหลักสูตรเดียวกัน");

        var sourceQuery = _db.ComponentGroups.AsNoTracking()
            .Include(x => x.GroupType).ThenInclude(x => x.ComponentType)
            .Include(x => x.ComponentCourses)
            .Where(x => x.MajorId == source.MajorId);

        if (request.GroupTypeId > 0)
        {
            sourceQuery = sourceQuery.Where(x => x.GroupTypeId == request.GroupTypeId);
        }
        else if (request.ComponentTypeId.HasValue && request.ComponentTypeId.Value > 0)
        {
            sourceQuery = sourceQuery.Where(x => x.GroupType.ComponentTypeId == request.ComponentTypeId.Value);
        }

        var sourceGroups = await sourceQuery.OrderBy(x => x.SortOrder).ToListAsync(ct);
        sourceGroups = sourceGroups.Where(CopyGroupPermission.CanCopyGroup).ToList();

        if (sourceGroups.Count == 0)
            throw new ArgumentException("ไม่พบกลุ่มวิชาต้นทางที่อนุญาตให้คัดลอก");

        var targetGroups = await _db.ComponentGroups
            .Where(x => x.MajorId == target.MajorId)
            .Include(x => x.GroupType).ThenInclude(x => x.ComponentType)
            .Include(x => x.ComponentCourses)
            .ToListAsync(ct);

        // วิชาในเอกเดียวกันห้ามซ้ำ: ตรวจกับรายวิชาทุกกลุ่มของวิชาเอกปลายทาง
        // และกับรายวิชาที่เพิ่งคัดลอกในรอบนี้ (กรณีต้นทางมีวิชาเดียวกันหลายกลุ่ม)
        var targetMajorCourseIds = targetGroups
            .SelectMany(x => x.ComponentCourses)
            .Select(x => x.CourseId)
            .ToHashSet();

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            int createdGroupCount = 0;
            int createdCourseRelationCount = 0;
            int skippedDuplicateCourseCount = 0;

            foreach (var sourceGroup in sourceGroups)
            {
                var existingTargetGroup = targetGroups.FirstOrDefault(x => x.GroupTypeId == sourceGroup.GroupTypeId);

                if (existingTargetGroup is null)
                {
                    var compTypeId = sourceGroup.GroupType.ComponentTypeId;
                    var nextSortOrder = await SortOrderManager.NextAsync(
                        _db.ComponentGroups.Where(x => x.MajorId == target.MajorId && x.GroupType.ComponentTypeId == compTypeId),
                        x => x.SortOrder,
                        ct);

                    var newGroup = new ComponentGroup
                    {
                        MajorId = target.MajorId,
                        GroupTypeId = sourceGroup.GroupTypeId,
                        MinCredits = sourceGroup.MinCredits,
                        SortOrder = nextSortOrder
                    };
                    _db.ComponentGroups.Add(newGroup);
                    await _db.SaveChangesAsync(ct);

                    targetGroups.Add(newGroup);
                    existingTargetGroup = newGroup;
                    createdGroupCount++;
                }
                else
                {
                    if (existingTargetGroup.MinCredits <= 0 && sourceGroup.MinCredits > 0)
                    {
                        existingTargetGroup.MinCredits = sourceGroup.MinCredits;
                        await _db.SaveChangesAsync(ct);
                    }
                }

                // Loaded via Include(GroupType).ThenInclude(ComponentType) and the FK is required.
                var sourceComponentType = sourceGroup.GroupType.ComponentType
                    ?? throw new InvalidOperationException("The group type is missing its component type.");

                if (!sourceComponentType.IsFreeElective && sourceGroup.ComponentCourses.Count > 0)
                {
                    foreach (var relation in sourceGroup.ComponentCourses)
                    {
                        if (!targetMajorCourseIds.Add(relation.CourseId))
                        {
                            skippedDuplicateCourseCount++;
                            continue;
                        }

                        var newRelation = new ComponentCourse
                        {
                            ComponentGroupId = existingTargetGroup.ComponentGroupId,
                            CourseId = relation.CourseId
                        };
                        _db.ComponentCourses.Add(newRelation);
                        existingTargetGroup.ComponentCourses.Add(newRelation);
                        createdCourseRelationCount++;
                    }
                    await _db.SaveChangesAsync(ct);
                }
            }

            await transaction.CommitAsync(ct);

            string msg = createdGroupCount > 0 || createdCourseRelationCount > 0
                ? $"คัดลอกกลุ่มวิชาสำเร็จ {createdGroupCount} กลุ่ม และผูกรายวิชา {createdCourseRelationCount} รายการ"
                : "ข้อมูลกลุ่มและรายวิชาทั้งหมดมีอยู่ในวิชาเอกปลายทางแล้ว";
            if (skippedDuplicateCourseCount > 0)
                msg += $" (ข้ามรายวิชาที่มีอยู่ในวิชาเอกแล้ว {skippedDuplicateCourseCount} รายการ)";

            return new CopyStructureResultDto
            {
                CreatedGroupCount = createdGroupCount,
                CreatedCourseRelationCount = createdCourseRelationCount,
                SkippedDuplicateCourseCount = skippedDuplicateCourseCount,
                Message = msg
            };
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    /// <summary>Maps each course already in the target major to the name of the group holding it.</summary>
    private static Dictionary<int, string> TargetCourseOwners(List<ComponentGroup> targetGroups)
    {
        var owners = new Dictionary<int, string>();
        foreach (var group in targetGroups.OrderBy(x => x.SortOrder))
        foreach (var relation in group.ComponentCourses)
            owners.TryAdd(relation.CourseId, group.GroupType.GroupTypeNameTh);
        return owners;
    }

    private static CopyCandidateDto ToCandidate(
        ComponentGroup group,
        List<ComponentGroup> targetGroups,
        Dictionary<int, string> targetCourseOwners)
    {
        var componentType = group.GroupType.ComponentType
            ?? throw new InvalidOperationException("The group type is missing its component type.");

        var matchingTargetGroup = targetGroups.FirstOrDefault(x => x.GroupTypeId == group.GroupTypeId);
        bool alreadyExists = matchingTargetGroup is not null;
        int targetCourseCount = matchingTargetGroup?.ComponentCourses.Count ?? 0;

        var courses = componentType.IsFreeElective
            ? []
            : group.ComponentCourses
                .OrderBy(x => x.Course.CourseCode)
                .Select(x => new CopyCourseDto
                {
                    CourseId = x.CourseId,
                    CourseCode = x.Course.CourseCode,
                    CourseNameTh = x.Course.CourseNameTh,
                    Credit = x.Course.Credit,
                    ExistingGroupTypeNameTh = targetCourseOwners.GetValueOrDefault(x.CourseId)
                })
                .ToList();
        int duplicateCourseCount = courses.Count(x => x.ExistingGroupTypeNameTh is not null);
        int newCourseCount = courses.Count - duplicateCourseCount;

        return new()
        {
            ComponentGroupId = group.ComponentGroupId,
            ComponentTypeId = group.GroupType.ComponentTypeId,
            ComponentTypeNameTh = componentType.ComponentTypeNameTh,
            GroupTypeId = group.GroupTypeId,
            GroupTypeNameTh = group.GroupType.GroupTypeNameTh,
            IsCore = group.GroupType.IsCore,
            IsCopyAllowed = group.GroupType.IsCopyAllowed,
            EffectiveCopyAllowed = CopyGroupPermission.CanCopyGroup(group),
            CourseCount = group.ComponentCourses.Count,
            MinCredits = group.MinCredits,
            AlreadyExistsInTarget = alreadyExists,
            TargetCourseCount = targetCourseCount,
            NewCourseCount = newCourseCount,
            DuplicateCourseCount = duplicateCourseCount,
            Courses = courses
        };
    }

    private async Task<Major> MajorAsync(int id, CancellationToken ct)
        => await _db.Majors.AsNoTracking().SingleOrDefaultAsync(x => x.MajorId == id, ct)
            ?? throw new ArgumentException("ไม่พบวิชาเอกที่ระบุ");
}
