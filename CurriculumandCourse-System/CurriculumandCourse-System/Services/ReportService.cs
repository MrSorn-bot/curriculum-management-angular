using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Report;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class ReportService(ApplicationDbContext db, IWebHostEnvironment environment) : IReportService
{
    public async Task<PagedResult<CurriculumReportDto>> GetCurriculumsAsync(
        ReportQueryParams q,
        CancellationToken ct = default)
    {
        var source = db.Curriculums
            .AsNoTracking()
            .Include(x => x.Majors)
            .AsQueryable();

        source = source.Where(x =>
            (!q.CurriculumId.HasValue || x.CurriculumId == q.CurriculumId) &&
            (!q.MajorId.HasValue || x.Majors.Any(m => m.MajorId == q.MajorId)) &&
            (!q.Year.HasValue || x.CurriculumYear == q.Year) &&
            (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
            (string.IsNullOrWhiteSpace(q.Search) ||
             x.CurriculumCode.Contains(q.Search) ||
             x.CurriculumNameTh.Contains(q.Search) ||
             (x.CurriculumNameEn ?? string.Empty).Contains(q.Search)));

        var count = await source.CountAsync(ct);
        var items = await source
            .OrderByDescending(x => x.CurriculumYear)
            .ThenBy(x => x.CurriculumCode)
            .Skip((q.PageIndex - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);

        return Page(
            items.Select(x => new CurriculumReportDto
            {
                CurriculumId = x.CurriculumId,
                CurriculumCode = x.CurriculumCode,
                CurriculumNameTh = x.CurriculumNameTh,
                CurriculumNameEn = x.CurriculumNameEn,
                CurriculumYear = x.CurriculumYear,
                CouncilApprovalDate = x.CouncilApprovalDate,
                DegreeLevel = x.DegreeLevel,
                DegreeNameTh = x.DegreeNameTh,
                Status = x.Status,
                Majors = x.Majors
                    .OrderBy(m => m.SortOrder)
                    .Select(Major)
                    .ToList()
            }).ToList(),
            count,
            q);
    }

    public async Task<PagedResult<CourseReportDto>> GetCoursesAsync(
        ReportQueryParams q,
        CancellationToken ct = default)
    {
        var source = db.Courses
            .AsNoTracking()
            .Include(x => x.CourseCategory)
                .ThenInclude(x => x.MajorMaster)
            .Include(x => x.ComponentCourses)
                .ThenInclude(x => x.ComponentGroup)
                .ThenInclude(x => x.Major)
                .ThenInclude(x => x.Curriculum)
            .AsQueryable();

        // Curriculum context is derived from component membership; course ownership
        // is derived from CourseCategory -> MajorMaster.
        source = source.Where(x =>
            x.CourseType == 0 &&
            (!q.CourseId.HasValue || x.CourseId == q.CourseId) &&
            (!q.MajorMasterId.HasValue || x.CourseCategory.MajorMasterId == q.MajorMasterId) &&
            ((!q.CurriculumId.HasValue && !q.MajorId.HasValue && !q.Year.HasValue) ||
             x.ComponentCourses.Any(c =>
                 (!q.CurriculumId.HasValue || c.ComponentGroup.Major.CurriculumId == q.CurriculumId) &&
                 (!q.MajorId.HasValue || c.ComponentGroup.MajorId == q.MajorId) &&
                 (!q.Year.HasValue || c.ComponentGroup.Major.Curriculum.CurriculumYear == q.Year))) &&
            (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
            (string.IsNullOrWhiteSpace(q.Search) ||
             (x.CourseCode ?? string.Empty).Contains(q.Search) ||
             x.CourseNameTh.Contains(q.Search) ||
             (x.CourseNameEn ?? string.Empty).Contains(q.Search)));

        var count = await source.CountAsync(ct);
        var items = await source
            .OrderBy(x => x.CourseCode)
            .Skip((q.PageIndex - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);

        return Page(items.Select(Course).ToList(), count, q);
    }

    public async Task<PagedResult<ShortCourseReportDto>> GetShortCoursesAsync(
        ReportQueryParams q,
        CancellationToken ct = default)
    {
        var source = db.Courses
            .AsNoTracking()
            .Include(x => x.CourseCategory)
                .ThenInclude(x => x.MajorMaster)
            .AsQueryable();

        source = source.Where(x =>
            x.CourseType == 1 &&
            (!q.CourseId.HasValue || x.CourseId == q.CourseId) &&
            (!q.MajorMasterId.HasValue || x.CourseCategory.MajorMasterId == q.MajorMasterId) &&
            (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
            (string.IsNullOrWhiteSpace(q.Search) ||
             (x.CourseCode ?? string.Empty).Contains(q.Search) ||
             x.CourseNameTh.Contains(q.Search) ||
             (x.CourseNameEn ?? string.Empty).Contains(q.Search)));

        var count = await source.CountAsync(ct);
        var items = await source
            .OrderBy(x => x.CourseNameTh)
            .Skip((q.PageIndex - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);

        return Page(
            items.Select(x => new ShortCourseReportDto
            {
                CourseId = x.CourseId,
                CourseCode = x.CourseCode,
                CourseNameTh = x.CourseNameTh,
                CourseNameEn = x.CourseNameEn,
                DescriptionTh = x.DescriptionTh,
                TotalHours = x.LectureHours + x.PracticeHours + x.SelfStudyHours,
                LectureHours = x.LectureHours,
                PracticeHours = x.PracticeHours,
                ResponsibleMajorNameTh = x.CourseCategory.MajorMaster.NameTh,
                Status = x.Status
            }).ToList(),
            count,
            q);
    }

    public async Task<PagedResult<CurriculumTransferReportDto>> GetCurriculumTransfersAsync(
        ReportQueryParams q,
        CancellationToken ct = default)
    {
        var source = db.CurriculumTransfers
            .AsNoTracking()
            .Include(x => x.OldCurriculum)
            .Include(x => x.NewCurriculum)
            .AsQueryable();

        source = source.Where(x =>
            (!q.CurriculumTransferId.HasValue || x.CurriculumTransferId == q.CurriculumTransferId) &&
            (!q.CurriculumId.HasValue ||
             x.OldCurriculumId == q.CurriculumId ||
             x.NewCurriculumId == q.CurriculumId) &&
            (!q.Year.HasValue ||
             x.OldCurriculum.CurriculumYear == q.Year ||
             x.NewCurriculum.CurriculumYear == q.Year) &&
            (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
            (string.IsNullOrWhiteSpace(q.Search) ||
             x.OldCurriculum.CurriculumCode.Contains(q.Search) ||
             x.OldCurriculum.CurriculumNameTh.Contains(q.Search) ||
             x.NewCurriculum.CurriculumCode.Contains(q.Search) ||
             x.NewCurriculum.CurriculumNameTh.Contains(q.Search)));

        var count = await source.CountAsync(ct);
        var items = await source
            .OrderBy(x => x.OldCurriculum.CurriculumYear)
            .ThenBy(x => x.NewCurriculum.CurriculumYear)
            .Skip((q.PageIndex - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);

        return Page(items.Select(Transfer).ToList(), count, q);
    }

    public async Task<PagedResult<CreditTransferReportDto>> GetCreditTransfersAsync(
        ReportQueryParams q,
        CancellationToken ct = default)
    {
        var source = db.ShortCourseTransfers
            .AsNoTracking()
            .Include(x => x.SourceCourse)
            .Include(x => x.TargetCourse)
            .Include(x => x.ComponentGroup!)
                .ThenInclude(x => x.Major)
                .ThenInclude(x => x.Curriculum)
            .AsQueryable();

        source = source.Where(x =>
            (!q.ShortCourseTransferId.HasValue || x.ShortCourseTransferId == q.ShortCourseTransferId) &&
            (!q.SourceCourseId.HasValue || x.SourceCourseId == q.SourceCourseId) &&
            (!q.TargetCourseId.HasValue || x.TargetCourseId == q.TargetCourseId) &&
            (!q.MajorId.HasValue || (x.ComponentGroup != null && x.ComponentGroup.MajorId == q.MajorId)) &&
            (!q.CurriculumId.HasValue ||
             (x.ComponentGroup != null && x.ComponentGroup.Major.CurriculumId == q.CurriculumId)) &&
            (!q.Year.HasValue ||
             (x.ComponentGroup != null && x.ComponentGroup.Major.Curriculum.CurriculumYear == q.Year)) &&
            (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
            (string.IsNullOrWhiteSpace(q.Search) ||
             x.SourceCourse.CourseNameTh.Contains(q.Search) ||
             x.TargetCourse.CourseNameTh.Contains(q.Search) ||
             (x.TargetCourse.CourseCode ?? string.Empty).Contains(q.Search)));

        var count = await source.CountAsync(ct);
        var items = await source
            .OrderBy(x => x.ShortCourseTransferId)
            .Skip((q.PageIndex - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);

        return Page(
            items.Select(x => new CreditTransferReportDto
            {
                ShortCourseTransferId = x.ShortCourseTransferId,
                ShortCourseId = x.SourceCourseId,
                ShortCourseCode = x.SourceCourse.CourseCode,
                ShortCourseNameTh = x.SourceCourse.CourseNameTh,
                TargetCourseId = x.TargetCourseId,
                TargetCourseCode = ReportCodeFormatter.FormatCourseCode(x.TargetCourse.CourseCode),
                TargetCourseNameTh = x.TargetCourse.CourseNameTh,
                TransferCredits = x.TransferCredits,
                TargetCourseCredit = x.TargetCourse.Credit,
                Curriculum = x.ComponentGroup is null ? null : Curriculum(x.ComponentGroup.Major.Curriculum),
                Major = x.ComponentGroup is null ? null : Major(x.ComponentGroup.Major),
                Status = x.Status
            }).ToList(),
            count,
            q);
    }

    public async Task<byte[]> CreatePdfAsync(
        string title,
        ReportQueryParams q,
        CancellationToken ct = default)
    {
        var lines = title switch
        {
            "Curriculums" => (await AllCurriculums(q, ct))
                .Select(x => $"{x.CurriculumCode} | {x.CurriculumNameTh} | พ.ศ. {x.CurriculumYear} | วันที่สภาเห็นชอบ: {x.CouncilApprovalDate?.ToString("yyyy-MM-dd") ?? "-"}"),
            "Courses" => (await AllCourses(q, ct))
                .Select(x => $"{x.ReportCourseCode} | {x.CourseNameTh} | {x.Credit} หน่วยกิต"),
            "Short courses" => (await AllShortCourses(q, ct))
                .Select(x => $"{x.CourseNameTh} | {x.TotalHours} ชั่วโมง"),
            "Curriculum transfers" => (await AllTransfers(q, ct))
                .Select(x => $"{x.OldCurriculum.CurriculumNameTh} พ.ศ. {x.OldCurriculum.CurriculumYear} → {x.NewCurriculum.CurriculumNameTh} พ.ศ. {x.NewCurriculum.CurriculumYear}"),
            _ => (await AllCredits(q, ct))
                .Select(x => $"{x.ShortCourseNameTh} → {x.TargetCourseCode} {x.TargetCourseNameTh} | {x.TransferCredits} หน่วยกิต")
        };

        return PdfReportWriter.Create(environment.WebRootPath, title, q, lines.ToList());
    }

    private async Task<List<CurriculumReportDto>> AllCurriculums(ReportQueryParams q, CancellationToken ct)
    {
        var exportQuery = CloneForExport(q);
        var result = new List<CurriculumReportDto>();
        PagedResult<CurriculumReportDto> page;
        do
        {
            page = await GetCurriculumsAsync(exportQuery, ct);
            result.AddRange(page.Data);
            exportQuery.PageIndex++;
        } while (result.Count < page.TotalCount);
        return result;
    }

    private async Task<List<CourseReportDto>> AllCourses(ReportQueryParams q, CancellationToken ct)
    {
        var exportQuery = CloneForExport(q);
        var result = new List<CourseReportDto>();
        PagedResult<CourseReportDto> page;
        do
        {
            page = await GetCoursesAsync(exportQuery, ct);
            result.AddRange(page.Data);
            exportQuery.PageIndex++;
        } while (result.Count < page.TotalCount);
        return result;
    }

    private async Task<List<ShortCourseReportDto>> AllShortCourses(ReportQueryParams q, CancellationToken ct)
    {
        var exportQuery = CloneForExport(q);
        var result = new List<ShortCourseReportDto>();
        PagedResult<ShortCourseReportDto> page;
        do
        {
            page = await GetShortCoursesAsync(exportQuery, ct);
            result.AddRange(page.Data);
            exportQuery.PageIndex++;
        } while (result.Count < page.TotalCount);
        return result;
    }

    private async Task<List<CurriculumTransferReportDto>> AllTransfers(ReportQueryParams q, CancellationToken ct)
    {
        var exportQuery = CloneForExport(q);
        var result = new List<CurriculumTransferReportDto>();
        PagedResult<CurriculumTransferReportDto> page;
        do
        {
            page = await GetCurriculumTransfersAsync(exportQuery, ct);
            result.AddRange(page.Data);
            exportQuery.PageIndex++;
        } while (result.Count < page.TotalCount);
        return result;
    }

    private async Task<List<CreditTransferReportDto>> AllCredits(ReportQueryParams q, CancellationToken ct)
    {
        var exportQuery = CloneForExport(q);
        var result = new List<CreditTransferReportDto>();
        PagedResult<CreditTransferReportDto> page;
        do
        {
            page = await GetCreditTransfersAsync(exportQuery, ct);
            result.AddRange(page.Data);
            exportQuery.PageIndex++;
        } while (result.Count < page.TotalCount);
        return result;
    }

    private static ReportQueryParams CloneForExport(ReportQueryParams q) => new()
    {
        Search = q.Search,
        Status = q.Status,
        CurriculumId = q.CurriculumId,
        MajorId = q.MajorId,
        MajorMasterId = q.MajorMasterId,
        Year = q.Year,
        CourseId = q.CourseId,
        CurriculumTransferId = q.CurriculumTransferId,
        ShortCourseTransferId = q.ShortCourseTransferId,
        SourceCourseId = q.SourceCourseId,
        TargetCourseId = q.TargetCourseId,
        Sort = q.Sort,
        PageIndex = 1,
        PageSize = 100
    };

    private static PagedResult<T> Page<T>(
        IReadOnlyList<T> data,
        int total,
        ReportQueryParams q) => new()
    {
        PageIndex = q.PageIndex,
        PageSize = q.PageSize,
        TotalCount = total,
        Data = data
    };

    private static MajorReportDto Major(Major x) => new()
    {
        MajorId = x.MajorId,
        MajorNameTh = x.MajorNameTh,
        MajorNameEn = x.MajorNameEn,
        Status = x.Status
    };

    private static CurriculumContextDto Curriculum(Curriculum x) => new()
    {
        CurriculumId = x.CurriculumId,
        CurriculumCode = x.CurriculumCode,
        CurriculumNameTh = x.CurriculumNameTh,
        CurriculumYear = x.CurriculumYear
    };

    private static CourseReportDto Course(Course x) => new()
    {
        CourseId = x.CourseId,
        CourseCode = x.CourseCode,
        ReportCourseCode = ReportCodeFormatter.FormatCourseCode(x.CourseCode),
        CourseNameTh = x.CourseNameTh,
        CourseNameEn = x.CourseNameEn,
        Credit = x.Credit,
        LectureHours = x.LectureHours,
        PracticeHours = x.PracticeHours,
        CourseType = x.CourseType,
        MajorMasterId = x.CourseCategory.MajorMasterId,
        MajorMasterNameTh = x.CourseCategory.MajorMaster.NameTh,
        Status = x.Status,
        Curriculums = x.ComponentCourses
            .Select(c => Curriculum(c.ComponentGroup.Major.Curriculum))
            .DistinctBy(c => c.CurriculumId)
            .ToList()
    };

    private static CurriculumTransferReportDto Transfer(CurriculumTransfer x) => new()
    {
        CurriculumTransferId = x.CurriculumTransferId,
        OldCurriculum = Curriculum(x.OldCurriculum),
        NewCurriculum = Curriculum(x.NewCurriculum),
        ComparisonFilePaths = x.ComparisonFilePaths,
        Status = x.Status
    };
}
