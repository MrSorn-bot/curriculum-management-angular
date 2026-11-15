using System.Linq.Expressions;
using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CourseCategory;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class CourseCategoryService(ApplicationDbContext db) : ICourseCategoryService
{
    private static readonly Expression<Func<CourseCategory, CourseCategoryDto>> Map = x => new()
    {
        CourseCategoryId = x.CourseCategoryId,
        MajorMasterId = x.MajorMasterId,
        MajorMasterCode = x.MajorMaster.MajorCode,
        MajorMasterNameTh = x.MajorMaster.NameTh,
        NameTh = x.NameTh,
        NameEn = x.NameEn,
        Description = x.Description,
        SortOrder = x.SortOrder,
        Status = x.Status
    };

    public async Task<PagedResult<CourseCategoryDto>> GetAllAsync(
        CourseCategoryQueryParams q,
        CancellationToken ct = default)
    {
        var source = db.CourseCategories
            .AsNoTracking()
            .Where(x =>
                (!q.MajorMasterId.HasValue || x.MajorMasterId == q.MajorMasterId) &&
                (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
                (string.IsNullOrWhiteSpace(q.Search) ||
                 x.NameTh.Contains(q.Search) ||
                 (x.NameEn ?? "").Contains(q.Search)))
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.NameTh)
            .Select(Map);

        return Paging.Create(
            q,
            await source.CountAsync(ct),
            await source.Skip(q.Skip()).Take(q.PageSize).ToListAsync(ct));
    }

    public Task<CourseCategoryDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.CourseCategories
            .AsNoTracking()
            .Where(x => x.CourseCategoryId == id)
            .Select(Map)
            .FirstOrDefaultAsync(ct);

    public async Task<CourseCategoryDto> CreateAsync(SaveCourseCategoryDto dto, CancellationToken ct = default)
    {
        Normalize(dto);
        await ValidateAsync(dto, null, ct);

        var category = new CourseCategory
        {
            MajorMasterId = dto.MajorMasterId,
            NameTh = dto.NameTh,
            NameEn = dto.NameEn,
            Description = dto.Description,
            SortOrder = await SortOrderManager.NextAsync(
                db.CourseCategories.Where(c => c.MajorMasterId == dto.MajorMasterId),
                c => c.SortOrder,
                ct),
            Status = dto.Status
        };

        db.Add(category);
        await db.SaveChangesAsync(ct);
        return (await GetByIdAsync(category.CourseCategoryId, ct))!;
    }

    public async Task<CourseCategoryDto?> UpdateAsync(int id, SaveCourseCategoryDto dto, CancellationToken ct = default)
    {
        Normalize(dto);
        await ValidateAsync(dto, id, ct);

        var category = await db.CourseCategories.FindAsync([id], ct);
        if (category is null)
            return null;

        category.MajorMasterId = dto.MajorMasterId;
        category.NameTh = dto.NameTh;
        category.NameEn = dto.NameEn;
        category.Description = dto.Description;
        category.Status = dto.Status;

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var category = await db.CourseCategories.FindAsync([id], ct);
        if (category is null)
            return false;

        if (await db.Courses.AnyAsync(c => c.CourseCategoryId == id, ct))
            throw new BusinessRuleException("ไม่สามารถลบหมวดวิชานี้ได้ เพราะมีรายวิชาที่ใช้งานอยู่");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var siblings = db.CourseCategories.Where(c => c.MajorMasterId == category.MajorMasterId);

        db.Remove(category);
        await db.SaveChangesAsync(ct);
        await SortOrderManager.NormalizeAfterDeleteAsync(
            db, siblings, c => c.SortOrder, (c, value) => c.SortOrder = value, ct);

        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task ReorderAsync(int id, ReorderRequest request, CancellationToken ct = default)
    {
        var category = await db.CourseCategories.SingleOrDefaultAsync(c => c.CourseCategoryId == id, ct)
            ?? throw new KeyNotFoundException();

        await SortOrderManager.ReorderAsync(
            db,
            db.CourseCategories.Where(c => c.MajorMasterId == category.MajorMasterId),
            category,
            c => c.SortOrder,
            (c, value) => c.SortOrder = value,
            request.NewOrder,
            ct);
    }

    private async Task ValidateAsync(SaveCourseCategoryDto dto, int? id, CancellationToken ct)
    {
        if (dto.MajorMasterId <= 0 || !await db.MajorMasters.AnyAsync(m => m.MajorMasterId == dto.MajorMasterId, ct))
            throw new ArgumentException("ไม่พบสาขาวิชาหลักที่ระบุ");

        if (string.IsNullOrWhiteSpace(dto.NameTh))
            throw new ArgumentException("กรุณากรอกชื่อภาษาไทย");

        if (dto.Status is not ("ACTIVE" or "INACTIVE"))
            throw new ArgumentException("สถานะต้องเป็น ACTIVE หรือ INACTIVE");

        var duplicate = await db.CourseCategories.AnyAsync(c =>
            c.MajorMasterId == dto.MajorMasterId &&
            c.NameTh == dto.NameTh &&
            (!id.HasValue || c.CourseCategoryId != id), ct);
        if (duplicate)
            throw new BusinessRuleException("ชื่อหมวดวิชานี้มีอยู่แล้วในสาขาวิชาหลักนี้");
    }

    private static void Normalize(SaveCourseCategoryDto dto)
    {
        dto.NameTh = dto.NameTh.Trim();
        dto.NameEn = string.IsNullOrWhiteSpace(dto.NameEn) ? null : dto.NameEn.Trim();
        dto.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
        dto.Status = string.IsNullOrWhiteSpace(dto.Status) ? "ACTIVE" : dto.Status.Trim().ToUpperInvariant();
    }
}
