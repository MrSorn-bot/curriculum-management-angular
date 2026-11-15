using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.MajorMaster;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;
namespace CurriculumandCourse_System.Services;
public sealed class MajorMasterService(ApplicationDbContext db) : IMajorMasterService
{
    public async Task<PagedResult<MajorMasterDto>> GetAllAsync(MajorMasterQueryParams q, CancellationToken ct = default) { var source = db.MajorMasters.AsNoTracking().Where(x => (!string.IsNullOrWhiteSpace(q.Status) ? x.Status == q.Status : true) && (string.IsNullOrWhiteSpace(q.Search) || x.NameTh.Contains(q.Search) || (x.NameEn ?? "").Contains(q.Search))).OrderBy(x => x.NameTh); return await Page(source.Select(Map), q, ct); }
    public Task<MajorMasterDto?> GetByIdAsync(int id, CancellationToken ct = default) => db.MajorMasters.AsNoTracking().Where(x => x.MajorMasterId == id).Select(Map).FirstOrDefaultAsync(ct);
    public async Task<MajorMasterDto> CreateAsync(SaveMajorMasterDto dto, CancellationToken ct = default) { Normalize(dto); Validate(dto); var x = new MajorMaster { MajorCode = null, NameTh = dto.NameTh, NameEn = dto.NameEn, Description = dto.Description, Status = dto.Status }; db.MajorMasters.Add(x); await db.SaveChangesAsync(ct); return (await GetByIdAsync(x.MajorMasterId, ct))!; }
    public async Task<MajorMasterDto?> UpdateAsync(int id, SaveMajorMasterDto dto, CancellationToken ct = default)
    {
        Normalize(dto);
        Validate(dto);

        var x = await db.MajorMasters.FindAsync([id], ct);
        if (x is null) return null;

        x.NameTh = dto.NameTh;
        x.NameEn = dto.NameEn;
        x.Description = dto.Description;
        x.Status = dto.Status;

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
    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default) { var x = await db.MajorMasters.FindAsync([id], ct); if (x is null) return false; if (await db.Majors.AnyAsync(m => m.MajorMasterId == id, ct) || await db.CourseCategories.AnyAsync(c => c.MajorMasterId == id, ct)) throw new InvalidOperationException("ไม่สามารถลบสาขาวิชาหลักนี้ได้ เพราะมีสาขาวิชาหรือหมวดวิชาที่ใช้งานอยู่"); db.Remove(x); await db.SaveChangesAsync(ct); return true; }
    private static readonly System.Linq.Expressions.Expression<Func<MajorMaster, MajorMasterDto>> Map = x => new() { MajorMasterId = x.MajorMasterId, NameTh = x.NameTh, NameEn = x.NameEn, Description = x.Description, Status = x.Status };
    private static async Task<PagedResult<T>> Page<T>(IQueryable<T> source, MajorMasterQueryParams q, CancellationToken ct) { var size = q.PageSize; var index = q.PageIndex; /* clamped by PagingQueryParams */ return new() { PageIndex = index, PageSize = size, TotalCount = await source.CountAsync(ct), Data = await source.Skip((index - 1) * size).Take(size).ToListAsync(ct) }; }
    private static void Normalize(SaveMajorMasterDto x) { x.NameTh = x.NameTh.Trim(); x.NameEn = string.IsNullOrWhiteSpace(x.NameEn) ? null : x.NameEn.Trim(); x.Description = string.IsNullOrWhiteSpace(x.Description) ? null : x.Description.Trim(); x.Status = string.IsNullOrWhiteSpace(x.Status) ? "ACTIVE" : x.Status.Trim().ToUpperInvariant(); }
    private static void Validate(SaveMajorMasterDto x) { if (string.IsNullOrWhiteSpace(x.NameTh)) throw new ArgumentException("NameTh is required."); if (x.Status is not ("ACTIVE" or "INACTIVE")) throw new ArgumentException("Status must be ACTIVE or INACTIVE."); }
}
