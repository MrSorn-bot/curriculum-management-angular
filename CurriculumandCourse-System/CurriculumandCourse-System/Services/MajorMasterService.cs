using System.Linq.Expressions;
using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.MajorMaster;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class MajorMasterService(ApplicationDbContext db) : IMajorMasterService
{
    private static readonly Expression<Func<MajorMaster, MajorMasterDto>> Map = x => new()
    {
        MajorMasterId = x.MajorMasterId,
        NameTh = x.NameTh,
        NameEn = x.NameEn,
        Description = x.Description,
        Status = x.Status
    };

    public async Task<PagedResult<MajorMasterDto>> GetAllAsync(MajorMasterQueryParams q, CancellationToken ct = default)
    {
        var source = db.MajorMasters
            .AsNoTracking()
            .Where(x =>
                (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
                (string.IsNullOrWhiteSpace(q.Search) ||
                 x.NameTh.Contains(q.Search) ||
                 (x.NameEn ?? "").Contains(q.Search)))
            .OrderBy(x => x.NameTh)
            .Select(Map);

        return Paging.Create(
            q,
            await source.CountAsync(ct),
            await source.Skip(q.Skip()).Take(q.PageSize).ToListAsync(ct));
    }

    public Task<MajorMasterDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.MajorMasters
            .AsNoTracking()
            .Where(x => x.MajorMasterId == id)
            .Select(Map)
            .FirstOrDefaultAsync(ct);

    public async Task<MajorMasterDto> CreateAsync(SaveMajorMasterDto dto, CancellationToken ct = default)
    {
        Normalize(dto);
        Validate(dto);

        var master = new MajorMaster
        {
            MajorCode = null,
            NameTh = dto.NameTh,
            NameEn = dto.NameEn,
            Description = dto.Description,
            Status = dto.Status
        };

        db.MajorMasters.Add(master);
        await db.SaveChangesAsync(ct);
        return (await GetByIdAsync(master.MajorMasterId, ct))!;
    }

    public async Task<MajorMasterDto?> UpdateAsync(int id, SaveMajorMasterDto dto, CancellationToken ct = default)
    {
        Normalize(dto);
        Validate(dto);

        var master = await db.MajorMasters.FindAsync([id], ct);
        if (master is null)
            return null;

        master.NameTh = dto.NameTh;
        master.NameEn = dto.NameEn;
        master.Description = dto.Description;
        master.Status = dto.Status;

        // Major is the curriculum-specific relation. Its display name is always sourced
        // from MajorMaster so users never have to maintain the same branch name twice.
        var linkedMajors = await db.Majors.Where(m => m.MajorMasterId == id).ToListAsync(ct);
        foreach (var major in linkedMajors)
        {
            major.MajorNameTh = dto.NameTh;
            major.MajorNameEn = dto.NameEn;
        }

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var master = await db.MajorMasters.FindAsync([id], ct);
        if (master is null)
            return false;

        var inUse =
            await db.Majors.AnyAsync(m => m.MajorMasterId == id, ct) ||
            await db.CourseCategories.AnyAsync(c => c.MajorMasterId == id, ct);
        if (inUse)
            throw new BusinessRuleException("ไม่สามารถลบสาขาวิชาหลักนี้ได้ เพราะมีสาขาวิชาหรือหมวดวิชาที่ใช้งานอยู่");

        db.Remove(master);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static void Normalize(SaveMajorMasterDto dto)
    {
        dto.NameTh = dto.NameTh.Trim();
        dto.NameEn = string.IsNullOrWhiteSpace(dto.NameEn) ? null : dto.NameEn.Trim();
        dto.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        dto.Status = string.IsNullOrWhiteSpace(dto.Status) ? "ACTIVE" : dto.Status.Trim().ToUpperInvariant();
    }

    private static void Validate(SaveMajorMasterDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.NameTh))
            throw new ArgumentException("กรุณากรอกชื่อภาษาไทย");

        if (dto.Status is not ("ACTIVE" or "INACTIVE"))
            throw new ArgumentException("สถานะต้องเป็น ACTIVE หรือ INACTIVE");
    }
}
