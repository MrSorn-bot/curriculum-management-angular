using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.ComponentGroupCopy;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

/// <summary>Copies one eligible group while retaining GroupType and Course master IDs.</summary>
public sealed class ComponentGroupCopyService : IComponentGroupCopyService
{
    private readonly ApplicationDbContext _db;
    public ComponentGroupCopyService(ApplicationDbContext db) => _db = db;

    public async Task<StructureCopyPreviewDto> GetPreviewAsync(int targetMajorId, CancellationToken ct = default)
    {
        var target = await MajorAsync(targetMajorId, ct);
        var majors = await _db.Majors.AsNoTracking()
            .Where(x => x.MajorId != target.MajorId && x.CurriculumId == target.CurriculumId)
            .Include(x => x.ComponentGroups).ThenInclude(x => x.GroupType).ThenInclude(x => x.ComponentType)
            .Include(x => x.ComponentGroups).ThenInclude(x => x.ComponentCourses)
            .OrderBy(x => x.MajorNameTh).ToListAsync(ct);
        var sources = majors.Select(source =>
        {
            var groups = source.ComponentGroups.Where(CopyGroupPermission.CanCopyGroup).OrderBy(x => x.SortOrder).Select(ToCandidate).ToList();
            return new StructureCopySourceDto { MajorId = source.MajorId, MajorNameTh = source.MajorNameTh, GroupCount = groups.Count, CourseCount = groups.Sum(x => x.CourseCount), Groups = groups };
        }).Where(x => x.Groups.Count != 0).ToList();
        return new StructureCopyPreviewDto { TargetMajorId = target.MajorId, TargetMajorNameTh = target.MajorNameTh, CurriculumId = target.CurriculumId, Sources = sources };
    }

    public async Task<CopyStructureResultDto> CopyAsync(CopyStructureRequestDto request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.GroupTypeId <= 0) throw new ArgumentException("กรุณาเลือกกลุ่มวิชาที่ต้องการคัดลอก");
        var source = await MajorAsync(request.SourceMajorId, ct);
        var target = await MajorAsync(request.TargetMajorId, ct);
        if (source.MajorId == target.MajorId || source.CurriculumId != target.CurriculumId) throw new ArgumentException("การคัดลอกต้องเลือกวิชาเอกอื่นในหลักสูตรเดียวกัน");
        var sourceGroup = await _db.ComponentGroups.AsNoTracking()
            .Include(x => x.GroupType).ThenInclude(x => x.ComponentType).Include(x => x.ComponentCourses)
            .SingleOrDefaultAsync(x => x.MajorId == source.MajorId && x.GroupTypeId == request.GroupTypeId, ct)
            ?? throw new ArgumentException("ไม่พบกลุ่มวิชาต้นทางที่ระบุ");
        if (!CopyGroupPermission.CanCopyGroup(sourceGroup)) throw new InvalidOperationException("กลุ่มวิชานี้ไม่ได้รับอนุญาตให้คัดลอก");
        var targetGroups = await _db.ComponentGroups.AsNoTracking().Where(x => x.MajorId == target.MajorId)
            .Include(x => x.GroupType).Include(x => x.ComponentCourses).ToListAsync(ct);
        if (targetGroups.Any(x => x.GroupTypeId == sourceGroup.GroupTypeId)) throw new InvalidOperationException("วิชาเอก / สาขาปลายทางมีกลุ่มวิชานี้อยู่แล้ว");
        if (sourceGroup.GroupType.IsCore && targetGroups.Any(x => x.GroupType.IsCore)) throw new InvalidOperationException("วิชาเอก / สาขาปลายทางมีกลุ่มวิชาแกนอยู่แล้ว");
        var sourceCourseIds = sourceGroup.ComponentCourses.Select(x => x.CourseId).ToHashSet();
        var conflicts = targetGroups.SelectMany(x => x.ComponentCourses).Select(x => x.CourseId).Where(sourceCourseIds.Contains).Distinct().ToList();
        if (conflicts.Count != 0) throw new InvalidOperationException("ไม่สามารถคัดลอกได้ เนื่องจากพบรายวิชาซ้ำในวิชาเอกปลายทาง: " + string.Join(", ", conflicts));
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var componentTypeId = sourceGroup.GroupType.ComponentTypeId;
            var nextSortOrder = await SortOrderManager.NextAsync(
                _db.ComponentGroups.Where(x => x.MajorId == target.MajorId && x.GroupType.ComponentTypeId == componentTypeId),
                x => x.SortOrder,
                ct);
            var copiedGroup = new ComponentGroup { MajorId = target.MajorId, GroupTypeId = sourceGroup.GroupTypeId, MinCredits = sourceGroup.MinCredits, SortOrder = nextSortOrder };
            _db.ComponentGroups.Add(copiedGroup);
            await _db.SaveChangesAsync(ct);
            if (!sourceGroup.GroupType.ComponentType.IsFreeElective)
                foreach (var relation in sourceGroup.ComponentCourses) _db.ComponentCourses.Add(new ComponentCourse { ComponentGroupId = copiedGroup.ComponentGroupId, CourseId = relation.CourseId });
            await _db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new CopyStructureResultDto { CreatedGroupCount = 1, CreatedCourseRelationCount = sourceGroup.GroupType.ComponentType.IsFreeElective ? 0 : sourceGroup.ComponentCourses.Count };
        }
        catch { await transaction.RollbackAsync(ct); throw; }
    }

    private static CopyCandidateDto ToCandidate(ComponentGroup group)
    {
        var componentType = group.GroupType.ComponentType
            ?? throw new InvalidOperationException("The group type is missing its component type.");

        return new()
        {
        ComponentGroupId = group.ComponentGroupId, ComponentTypeId = group.GroupType.ComponentTypeId,
        ComponentTypeNameTh = componentType.ComponentTypeNameTh, GroupTypeId = group.GroupTypeId,
        GroupTypeNameTh = group.GroupType.GroupTypeNameTh, IsCore = group.GroupType.IsCore,
        IsCopyAllowed = group.GroupType.IsCopyAllowed, EffectiveCopyAllowed = CopyGroupPermission.CanCopyGroup(group),
        CourseCount = group.ComponentCourses.Count, MinCredits = group.MinCredits
        };
    }

    private async Task<Major> MajorAsync(int id, CancellationToken ct)
        => await _db.Majors.AsNoTracking().SingleOrDefaultAsync(x => x.MajorId == id, ct)
            ?? throw new ArgumentException("ไม่พบวิชาเอกที่ระบุ");
}
