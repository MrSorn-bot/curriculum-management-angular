using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Report;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CurriculumandCourse_System.Services;

internal sealed record PdfReportColumn(string Header, double Weight);

internal sealed record PdfReportRow(IReadOnlyList<string> Cells, bool IsSection = false);

internal sealed record PdfReportDocument(
    string Title,
    ReportQueryParams Query,
    IReadOnlyList<string> HeaderDetails,
    IReadOnlyList<PdfReportColumn> Columns,
    IReadOnlyList<PdfReportRow> Rows,
    int RecordCount,
    bool Landscape = false);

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
            (string.IsNullOrWhiteSpace(q.DegreeLevel) || x.DegreeLevel == q.DegreeLevel) &&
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
                CurriculumType = x.CurriculumType,
                StartAcademicYear = x.StartAcademicYear,
                CouncilApprovalDate = x.CouncilApprovalDate,
                DegreeLevel = x.DegreeLevel,
                DegreeNameTh = x.DegreeNameTh,
                DegreeNameEn = x.DegreeNameEn,
                DegreeAbbrTh = x.DegreeAbbrTh,
                DegreeAbbrEn = x.DegreeAbbrEn,
                Description = x.Description,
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
            x.CourseType != 1 &&
            (!q.CourseId.HasValue || x.CourseId == q.CourseId) &&
            (!q.CourseCategoryId.HasValue || x.CourseCategoryId == q.CourseCategoryId) &&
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
        var targetMatchingSourceIds = new List<int>();
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            targetMatchingSourceIds = await db.ShortCourseTransfers
                .AsNoTracking()
                .Where(t => t.TargetCourse.CourseNameTh.Contains(q.Search) ||
                            (t.TargetCourse.CourseCode != null && t.TargetCourse.CourseCode.Contains(q.Search)))
                .Select(t => t.SourceCourseId)
                .Distinct()
                .ToListAsync(ct);
        }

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
             (x.CourseNameEn ?? string.Empty).Contains(q.Search) ||
             targetMatchingSourceIds.Contains(x.CourseId)));

        var count = await source.CountAsync(ct);
        var items = await source
            .OrderBy(x => x.CourseNameTh)
            .Skip((q.PageIndex - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync(ct);

        var courseIds = items.Select(x => x.CourseId).ToList();
        var transfers = courseIds.Count == 0
            ? []
            : await db.ShortCourseTransfers
                .AsNoTracking()
                .Where(t => courseIds.Contains(t.SourceCourseId))
                .Include(t => t.TargetCourse)
                    .ThenInclude(tc => tc.CourseCategory)
                        .ThenInclude(cc => cc.MajorMaster)
                .ToListAsync(ct);

        var transfersByCourseId = transfers
            .GroupBy(t => t.SourceCourseId)
            .ToDictionary(g => g.Key, g => g.OrderBy(t => t.TargetCourse.CourseCode).ToList());

        return Page(
            items.Select(x =>
            {
                var courseTransfers = transfersByCourseId.GetValueOrDefault(x.CourseId) ?? [];
                return new ShortCourseReportDto
                {
                    CourseId = x.CourseId,
                    CourseCode = x.CourseCode,
                    CourseNameTh = x.CourseNameTh,
                    CourseNameEn = x.CourseNameEn,
                    CourseYear = x.CourseYear,
                    DescriptionTh = x.DescriptionTh,
                    DescriptionEn = x.DescriptionEn,
                    TotalHours = x.LectureHours + x.PracticeHours + x.SelfStudyHours,
                    LectureHours = x.LectureHours,
                    PracticeHours = x.PracticeHours,
                    SelfStudyHours = x.SelfStudyHours,
                    CourseCategoryNameTh = x.CourseCategory.NameTh,
                    ResponsibleMajorNameTh = x.CourseCategory.MajorMaster.NameTh,
                    Status = x.Status,
                    TransferCourses = courseTransfers.Select(t => new ShortCourseTransferItemReportDto
                    {
                        ShortCourseTransferId = t.ShortCourseTransferId,
                        TargetCourseId = t.TargetCourseId,
                        TargetCourseCode = ReportCodeFormatter.FormatCourseCode(t.TargetCourse.CourseCode),
                        TargetCourseNameTh = t.TargetCourse.CourseNameTh,
                        TargetCourseNameEn = t.TargetCourse.CourseNameEn,
                        TargetCourseCategoryNameTh = t.TargetCourse.CourseCategory?.NameTh ?? string.Empty,
                        TargetCourseMajorMasterNameTh = t.TargetCourse.CourseCategory?.MajorMaster?.NameTh ?? string.Empty,
                        TargetCourseCredit = t.TargetCourse.Credit,
                        TransferCredits = t.TransferCredits,
                        Status = t.Status
                    }).ToList()
                };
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
                .ThenInclude(x => x.CourseCategory)
                    .ThenInclude(x => x.MajorMaster)
            .Include(x => x.TargetCourse)
                .ThenInclude(x => x.ComponentCourses)
                    .ThenInclude(x => x.ComponentGroup)
                        .ThenInclude(x => x.Major)
                            .ThenInclude(x => x.Curriculum)
            .Include(x => x.TargetCourse)
                .ThenInclude(x => x.ComponentCourses)
                    .ThenInclude(x => x.ComponentGroup)
                        .ThenInclude(x => x.GroupType)
                            .ThenInclude(x => x.ComponentType)
            .Include(x => x.ComponentGroup!)
                .ThenInclude(x => x.Major)
                .ThenInclude(x => x.Curriculum)
            .AsQueryable();

        source = source.Where(x =>
            (!q.ShortCourseTransferId.HasValue || x.ShortCourseTransferId == q.ShortCourseTransferId) &&
            (!q.SourceCourseId.HasValue || x.SourceCourseId == q.SourceCourseId) &&
            (!q.TargetCourseId.HasValue || x.TargetCourseId == q.TargetCourseId) &&
            (!q.MajorId.HasValue ||
             (x.ComponentGroup != null && x.ComponentGroup.MajorId == q.MajorId) ||
             x.TargetCourse.ComponentCourses.Any(cc => cc.ComponentGroup.MajorId == q.MajorId)) &&
            (!q.CurriculumId.HasValue ||
             (x.ComponentGroup != null && x.ComponentGroup.Major.CurriculumId == q.CurriculumId) ||
             x.TargetCourse.ComponentCourses.Any(cc => cc.ComponentGroup.Major.CurriculumId == q.CurriculumId)) &&
            (!q.Year.HasValue ||
             (x.ComponentGroup != null && x.ComponentGroup.Major.Curriculum.CurriculumYear == q.Year) ||
             x.TargetCourse.ComponentCourses.Any(cc => cc.ComponentGroup.Major.Curriculum.CurriculumYear == q.Year)) &&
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
            items.Select(x =>
            {
                var curriculumDetails = x.TargetCourse.ComponentCourses
                    .Where(cc => cc.ComponentGroup?.Major?.Curriculum != null)
                    .GroupBy(cc => new
                    {
                        cc.ComponentGroup.Major.Curriculum.CurriculumId,
                        cc.ComponentGroup.Major.Curriculum.CurriculumCode,
                        cc.ComponentGroup.Major.Curriculum.CurriculumNameTh,
                        cc.ComponentGroup.Major.Curriculum.CurriculumYear
                    })
                    .Select(g => new CreditTransferCurriculumDto
                    {
                        CurriculumId = g.Key.CurriculumId,
                        CurriculumCode = g.Key.CurriculumCode,
                        CurriculumNameTh = g.Key.CurriculumNameTh,
                        CurriculumYear = g.Key.CurriculumYear,
                        Majors = g.Select(cc => cc.ComponentGroup.Major.MajorNameTh)
                                  .Where(m => !string.IsNullOrWhiteSpace(m))
                                  .Distinct()
                                  .ToList(),
                        ComponentGroups = g.Select(cc => cc.ComponentGroup.GroupType?.GroupTypeNameTh ?? string.Empty)
                                           .Where(gt => !string.IsNullOrWhiteSpace(gt))
                                           .Distinct()
                                           .ToList()
                    })
                    .OrderBy(c => c.CurriculumCode)
                    .ThenBy(c => c.CurriculumYear)
                    .ToList();

                if (curriculumDetails.Count == 0 && x.ComponentGroup?.Major?.Curriculum != null)
                {
                    curriculumDetails.Add(new CreditTransferCurriculumDto
                    {
                        CurriculumId = x.ComponentGroup.Major.Curriculum.CurriculumId,
                        CurriculumCode = x.ComponentGroup.Major.Curriculum.CurriculumCode,
                        CurriculumNameTh = x.ComponentGroup.Major.Curriculum.CurriculumNameTh,
                        CurriculumYear = x.ComponentGroup.Major.Curriculum.CurriculumYear,
                        Majors = [x.ComponentGroup.Major.MajorNameTh],
                        ComponentGroups = [x.ComponentGroup.GroupType?.GroupTypeNameTh ?? string.Empty]
                    });
                }

                var primaryCurriculum = x.ComponentGroup != null
                    ? Curriculum(x.ComponentGroup.Major.Curriculum)
                    : curriculumDetails.FirstOrDefault() is { } firstCurr
                        ? new CurriculumContextDto
                        {
                            CurriculumId = firstCurr.CurriculumId,
                            CurriculumCode = firstCurr.CurriculumCode,
                            CurriculumNameTh = firstCurr.CurriculumNameTh,
                            CurriculumYear = firstCurr.CurriculumYear
                        }
                        : null;

                var primaryMajor = x.ComponentGroup != null
                    ? Major(x.ComponentGroup.Major)
                    : x.TargetCourse.ComponentCourses.FirstOrDefault()?.ComponentGroup?.Major is { } firstMajor
                        ? Major(firstMajor)
                        : null;

                return new CreditTransferReportDto
                {
                    ShortCourseTransferId = x.ShortCourseTransferId,
                    ShortCourseId = x.SourceCourseId,
                    ShortCourseCode = x.SourceCourse.CourseCode,
                    ShortCourseNameTh = x.SourceCourse.CourseNameTh,
                    TargetCourseId = x.TargetCourseId,
                    TargetCourseCode = ReportCodeFormatter.FormatCourseCode(x.TargetCourse.CourseCode),
                    TargetCourseNameTh = x.TargetCourse.CourseNameTh,
                    TargetCourseNameEn = x.TargetCourse.CourseNameEn,
                    TargetCourseCategoryNameTh = x.TargetCourse.CourseCategory?.NameTh ?? string.Empty,
                    TargetCourseMajorMasterNameTh = x.TargetCourse.CourseCategory?.MajorMaster?.NameTh ?? string.Empty,
                    TransferCredits = x.TransferCredits,
                    TargetCourseCredit = x.TargetCourse.Credit,
                    Curriculum = primaryCurriculum,
                    Major = primaryMajor,
                    Curriculums = curriculumDetails,
                    Status = x.Status
                };
            }).ToList(),
            count,
            q);
    }

    public async Task<byte[]> CreatePdfAsync(
        string title,
        ReportQueryParams q,
        CancellationToken ct = default)
    {
        var report = title switch
        {
            "Curriculums" => BuildCurriculumReport(await AllCurriculums(q, ct), q),
            "Courses" => BuildCourseReport(await AllCourses(q, ct), q),
            "Short courses" => BuildShortCourseReport(await AllShortCourses(q, ct), q),
            "Curriculum transfers" => BuildCurriculumTransferReport(await AllTransfers(q, ct), q),
            _ => await BuildCreditTransferReportAsync(q, ct)
        };

        return PdfReportWriter.Create(environment.WebRootPath, report);
    }

    public async Task<byte[]> CreateMajorStructurePdfAsync(
        int majorId,
        CancellationToken ct = default)
    {
        var major = await db.Majors
            .AsNoTracking()
            .Include(x => x.Curriculum)
            .Include(x => x.ComponentGroups)
                .ThenInclude(x => x.GroupType)
                .ThenInclude(x => x.ComponentType)
            .Include(x => x.ComponentGroups)
                .ThenInclude(x => x.ComponentCourses)
                .ThenInclude(x => x.Course)
            .SingleOrDefaultAsync(x => x.MajorId == majorId, ct);

        if (major is null)
            throw new KeyNotFoundException($"ไม่พบสาขาวิชา ID {majorId}");

        var groups = major.ComponentGroups
            .OrderBy(x => x.GroupType.ComponentType?.SortOrder ?? int.MaxValue)
            .ThenBy(x => x.SortOrder)
            .ToList();

        var rows = new List<PdfReportRow>();
        var sequence = 0;
        foreach (var group in groups)
        {
            var componentTypeName = group.GroupType.ComponentType?.ComponentTypeNameTh ?? "หมวดวิชา";
            rows.Add(new PdfReportRow(
                [$"หมวด: {componentTypeName} | กลุ่ม: {group.GroupType.GroupTypeNameTh} | ลำดับ: {group.SortOrder} | หน่วยกิตขั้นต่ำ: {group.MinCredits} | กลุ่มแกน: {(group.GroupType.IsCore ? "ใช่" : "ไม่ใช่")}"],
                IsSection: true));

            var courses = group.ComponentCourses
                .Where(x => x.Course.CourseType != 1)
                .OrderBy(x => x.Course.CourseCode)
                .ToList();

            if (courses.Count == 0)
            {
                rows.Add(new PdfReportRow(["-", "-", "ยังไม่ได้กำหนดรายวิชา", group.GroupType.GroupTypeNameTh, "-", "-", "-", "-"]));
                continue;
            }

            rows.AddRange(courses.Select(x => new PdfReportRow(
            [
                (++sequence).ToString(),
                x.Course.CourseCode ?? "-",
                $"{x.Course.CourseNameTh} | {x.Course.CourseNameEn ?? "-"} | ปี {x.Course.CourseYear?.ToString() ?? "-"}",
                group.GroupType.GroupTypeNameTh,
                $"{componentTypeName} / {group.GroupType.GroupTypeNameTh}",
                x.Course.Credit.ToString(),
                HoursText(x.Course.CourseType, x.Course.LectureHours, x.Course.PracticeHours, x.Course.SelfStudyHours),
                x.Course.Status
            ])));
        }

        var curriculum = major.Curriculum;
        var headerDetails = new[]
        {
            $"หลักสูตร: {curriculum.CurriculumCode} | {curriculum.CurriculumNameTh} | พ.ศ. {curriculum.CurriculumYear} | เริ่มใช้ พ.ศ. {curriculum.StartAcademicYear}",
            $"ระดับ/ปริญญา: {DegreeLevelLabel(curriculum.DegreeLevel)} | {MajorDegreeText(curriculum, major)} | อนุมัติ {curriculum.CouncilApprovalDate?.ToString("dd/MM/yyyy") ?? "ไม่ระบุ"}",
            $"สาขา: {major.MajorCode} | {major.MajorNameTh} | หน่วยกิตขั้นต่ำรวม {major.MinTotalCredits} | สถานะ {major.Status}",
            $"ทั้งหมด {groups.Select(x => x.GroupType.ComponentTypeId).Distinct().Count()} หมวด | {groups.Count} กลุ่ม | {sequence} รายวิชา"
        };

        var report = new PdfReportDocument(
            "โครงสร้างหลักสูตร",
            new ReportQueryParams { MajorId = majorId },
            headerDetails,
            [
                new("ลำดับ", 0.55),
                new("รหัสวิชา", 1.0),
                new("ชื่อวิชา", 2.5),
                new("ประเภท", 1.3),
                new("กลุ่มสาระ / หมวด", 2.2),
                new("หน่วยกิต", 0.8),
                new("เวลา (บรรยาย / ปฏิบัติ / ศึกษาเอง)", 1.8),
                new("สถานะ", 0.8)
            ],
            rows,
            sequence,
            Landscape: false);

        return PdfReportWriter.Create(environment.WebRootPath, report);
    }

    /// <summary>
    /// Internships show one hour count; other courses show lecture / practice / self-study.
    /// </summary>
    private static string HoursText(byte courseType, int lectureHours, int practiceHours, int selfStudyHours) =>
        courseType == 2
            ? $"ฝึกงาน {lectureHours + practiceHours + selfStudyHours} ชม."
            : $"{lectureHours} / {practiceHours} / {selfStudyHours}";

    private static PdfReportDocument BuildCurriculumReport(
        IReadOnlyList<CurriculumReportDto> items,
        ReportQueryParams query) => new(
        "รายงานหลักสูตร",
        query,
        [$"จำนวนหลักสูตร {items.Count} รายการ"],
        [
            new("ลำดับ", 0.5), new("รหัส", 1.1), new("หลักสูตร / ปริญญา", 3.4),
            new("ระดับ", 0.8), new("ประเภทหลักสูตร", 1.0),
            new("วันที่อนุมัติ", 0.9), new("สถานะ", 0.7)
        ],
        items.Select((item, index) => new PdfReportRow(
        [
            (index + 1).ToString(),
            item.CurriculumCode,
            CurriculumNameCell(item),
            DegreeLevelLabel(item.DegreeLevel),
            CurriculumTypeLabel(item.CurriculumType),
            item.CouncilApprovalDate?.ToString("dd/MM/yyyy") ?? "ไม่ระบุ",
            item.Status
        ])).ToList(),
        items.Count,
        Landscape: true);

    private static PdfReportDocument BuildCourseReport(
        IReadOnlyList<CourseReportDto> items,
        ReportQueryParams query) => new(
        "รายงานรายวิชา",
        query,
        [$"รายวิชาปกติ {items.Count} รายการ"],
        [
            new("ลำดับ", 0.5), new("รหัสวิชา", 0.9), new("ชื่อวิชา", 2.3),
            new("ประเภท / เจ้าของ", 1.5), new("ปี", 0.6), new("หน่วยกิต", 0.7),
            new("ชั่วโมง บรรยาย/ปฏิบัติ/ศึกษาเอง", 1.5), new("หลักสูตรที่ใช้", 1.4), new("สถานะ", 0.7)
        ],
        items.Select((item, index) => new PdfReportRow(
        [
            (index + 1).ToString(), item.ReportCourseCode,
            $"{item.CourseNameTh} | {item.CourseNameEn ?? "-"}",
            $"{item.CourseCategoryNameTh} | {item.MajorMasterNameTh}",
            item.CourseYear?.ToString() ?? "-", item.Credit.ToString(),
            HoursText(item.CourseType, item.LectureHours, item.PracticeHours, item.SelfStudyHours),
            string.Join("; ", item.Curriculums.Select(x => $"{x.CurriculumCode} พ.ศ. {x.CurriculumYear}")),
            item.Status
        ])).ToList(),
        items.Count,
        Landscape: false);

    private static PdfReportDocument BuildShortCourseReport(
        IReadOnlyList<ShortCourseReportDto> items,
        ReportQueryParams query)
    {
        var totalTransfers = items.Sum(x => x.TransferCourses.Count);
        var totalTransferCredits = items.Sum(x => x.TransferCourses.Sum(t => t.TransferCredits));

        var headerDetails = new List<string>
        {
            $"หลักสูตร/รายวิชาระยะสั้น {items.Count} รายการ",
            $"รวมรายวิชาปกติที่เทียบได้ {totalTransfers} รายการ | รวมหน่วยกิตที่เทียบได้ {totalTransferCredits} หน่วยกิต"
        };

        var columns = new List<PdfReportColumn>
        {
            new("ลำดับ", 0.55),
            new("รหัสวิชาปกติ", 1.05),
            new("ชื่อรายวิชาปกติที่เทียบได้", 2.6),
            new("หมวดวิชา / ผู้รับผิดชอบ", 2.0),
            new("หน่วยกิตวิชา", 0.8),
            new("หน่วยกิตที่เทียบ", 0.8),
            new("สถานะ", 0.7)
        };

        var rows = new List<PdfReportRow>();

        if (items.Count == 0)
        {
            rows.Add(new PdfReportRow(["-", "-", "ไม่พบข้อมูลหลักสูตรระยะสั้น", "-", "-", "-", "-"]));
        }
        else
        {
            foreach (var item in items)
            {
                var shortCourseCode = !string.IsNullOrWhiteSpace(item.CourseCode)
                    ? ReportCodeFormatter.FormatCourseCode(item.CourseCode)
                    : "-";
                var shortCourseTitle = string.IsNullOrWhiteSpace(item.CourseNameEn)
                    ? item.CourseNameTh
                    : $"{item.CourseNameTh} ({item.CourseNameEn})";
                var hoursInfo = item.TotalHours > 0 ? $"{item.TotalHours} ชม." : "-";
                var categoryInfo = !string.IsNullOrWhiteSpace(item.ResponsibleMajorNameTh)
                    ? $"{item.CourseCategoryNameTh} / {item.ResponsibleMajorNameTh}"
                    : item.CourseCategoryNameTh;

                var sectionText = $"หลักสูตรระยะสั้น: {shortCourseCode} {shortCourseTitle} | {categoryInfo} | เวลา {hoursInfo} | เทียบได้ {item.TransferCourses.Count} วิชา | สถานะ: {item.Status}";

                rows.Add(new PdfReportRow([sectionText], IsSection: true));

                if (item.TransferCourses.Count == 0)
                {
                    rows.Add(new PdfReportRow(["-", "-", "ยังไม่มีรายวิชาปกติที่เทียบได้สำหรับหลักสูตรนี้", "-", "-", "-", "-"]));
                }
                else
                {
                    var seq = 0;
                    foreach (var transfer in item.TransferCourses)
                    {
                        var courseName = string.IsNullOrWhiteSpace(transfer.TargetCourseNameEn)
                            ? transfer.TargetCourseNameTh
                            : $"{transfer.TargetCourseNameTh}\n{transfer.TargetCourseNameEn}";

                        var catMajor = !string.IsNullOrWhiteSpace(transfer.TargetCourseMajorMasterNameTh)
                            ? $"{transfer.TargetCourseCategoryNameTh} / {transfer.TargetCourseMajorMasterNameTh}"
                            : (!string.IsNullOrWhiteSpace(transfer.TargetCourseCategoryNameTh) ? transfer.TargetCourseCategoryNameTh : "-");

                        rows.Add(new PdfReportRow(
                        [
                            (++seq).ToString(),
                            transfer.TargetCourseCode,
                            courseName,
                            catMajor,
                            transfer.TargetCourseCredit.ToString(),
                            transfer.TransferCredits.ToString(),
                            transfer.Status
                        ]));
                    }
                }
            }
        }

        return new PdfReportDocument(
            "รายงานคลังหน่วยกิตหลักสูตรระยะสั้น",
            query,
            headerDetails,
            columns,
            rows,
            items.Count,
            Landscape: false);
    }

    private static PdfReportDocument BuildCurriculumTransferReport(
        IReadOnlyList<CurriculumTransferReportDto> items,
        ReportQueryParams query) => new(
        "รายงานการเทียบหลักสูตร",
        query,
        [$"รายการเทียบหลักสูตร {items.Count} รายการ"],
        [
            new("ลำดับ", 0.5), new("หลักสูตรเดิม", 2.0), new("หลักสูตรใหม่", 2.0),
            new("เอกสารแนบ", 2.4), new("สถานะ", 0.8)
        ],
        items.Select((item, index) => new PdfReportRow(
        [
            (index + 1).ToString(),
            $"{item.OldCurriculum.CurriculumCode} | {item.OldCurriculum.CurriculumNameTh} | พ.ศ. {item.OldCurriculum.CurriculumYear}",
            $"{item.NewCurriculum.CurriculumCode} | {item.NewCurriculum.CurriculumNameTh} | พ.ศ. {item.NewCurriculum.CurriculumYear}",
            string.Join(", ", (item.ComparisonFilePaths ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(path => Path.GetFileName(path.Replace('\\', '/')))),
            item.Status
        ])).ToList(),
        items.Count,
        Landscape: false);

    private async Task<PdfReportDocument> BuildCreditTransferReportAsync(
        ReportQueryParams q,
        CancellationToken ct)
    {
        var items = await AllCredits(q, ct);

        if (q.SourceCourseId.HasValue)
        {
            var sourceCourse = await db.Courses
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.CourseId == q.SourceCourseId.Value, ct);

            return BuildShortCourseCreditTransferReport(items, q, sourceCourse);
        }

        return BuildCreditTransferReport(items, q);
    }

    private static PdfReportDocument BuildShortCourseCreditTransferReport(
        IReadOnlyList<CreditTransferReportDto> items,
        ReportQueryParams query,
        Course? sourceCourse)
    {
        var sourceCode = sourceCourse?.CourseCode ?? items.FirstOrDefault()?.ShortCourseCode;
        var sourceName = sourceCourse?.CourseNameTh ?? items.FirstOrDefault()?.ShortCourseNameTh ?? "ไม่ระบุ";
        var sourceLabel = string.IsNullOrWhiteSpace(sourceCode)
            ? sourceName
            : $"{ReportCodeFormatter.FormatCourseCode(sourceCode)} | {sourceName}";

        var distinctTargetCourses = items.Select(x => x.TargetCourseId).Distinct().Count();
        var totalCredits = items.Sum(x => x.TransferCredits);

        var headerDetails = new List<string>
        {
            $"หลักสูตร/รายวิชาระยะสั้น: {sourceLabel}",
            $"เทียบได้ {distinctTargetCourses} รายวิชา | รวมหน่วยกิตที่เทียบได้ {totalCredits} หน่วยกิต"
        };

        var columns = new List<PdfReportColumn>
        {
            new("ลำดับ", 0.55),
            new("รหัสวิชาปกติ", 1.05),
            new("ชื่อรายวิชาปกติที่เทียบได้", 2.6),
            new("หมวดวิชา / ผู้รับผิดชอบ", 2.0),
            new("หน่วยกิตวิชา", 0.8),
            new("หน่วยกิตที่เทียบ", 0.8),
            new("สถานะ", 0.7)
        };

        var rows = new List<PdfReportRow>();
        var seq = 0;

        if (items.Count == 0)
        {
            rows.Add(new PdfReportRow(["-", "-", "ยังไม่มีรายวิชาที่เทียบได้สำหรับหลักสูตรนี้", "-", "-", "-", "-"]));
        }
        else
        {
            foreach (var item in items.OrderBy(x => x.TargetCourseCode))
            {
                var courseName = string.IsNullOrWhiteSpace(item.TargetCourseNameEn)
                    ? item.TargetCourseNameTh
                    : $"{item.TargetCourseNameTh}\n{item.TargetCourseNameEn}";

                var catMajor = !string.IsNullOrWhiteSpace(item.TargetCourseMajorMasterNameTh)
                    ? $"{item.TargetCourseCategoryNameTh} / {item.TargetCourseMajorMasterNameTh}"
                    : (!string.IsNullOrWhiteSpace(item.TargetCourseCategoryNameTh) ? item.TargetCourseCategoryNameTh : "-");

                rows.Add(new PdfReportRow(
                [
                    (++seq).ToString(),
                    item.TargetCourseCode,
                    courseName,
                    catMajor,
                    item.TargetCourseCredit.ToString(),
                    item.TransferCredits.ToString(),
                    item.Status
                ]));
            }
        }

        return new PdfReportDocument(
            "รายงานการเทียบโอนหน่วยกิตหลักสูตรระยะสั้น",
            query,
            headerDetails,
            columns,
            rows,
            distinctTargetCourses,
            Landscape: false);
    }

    private static PdfReportDocument BuildCreditTransferReport(
        IReadOnlyList<CreditTransferReportDto> items,
        ReportQueryParams query) => new(
        "รายงานการเทียบโอนหน่วยกิต",
        query,
        [$"รายการเทียบโอน {items.Count} รายการ"],
        [
            new("ลำดับ", 0.5), new("หลักสูตร/รายวิชาต้นทาง", 2.0), new("รายวิชาปกติที่เทียบได้", 2.2),
            new("หมวดวิชา / ผู้รับผิดชอบ", 2.0), new("หน่วยกิตรายวิชา", 0.8), new("หน่วยกิตที่เทียบ", 0.8),
            new("สถานะ", 0.7)
        ],
        items.Select((item, index) =>
        {
            var catMajor = !string.IsNullOrWhiteSpace(item.TargetCourseMajorMasterNameTh)
                ? $"{item.TargetCourseCategoryNameTh} / {item.TargetCourseMajorMasterNameTh}"
                : (!string.IsNullOrWhiteSpace(item.TargetCourseCategoryNameTh) ? item.TargetCourseCategoryNameTh : "-");

            return new PdfReportRow(
            [
                (index + 1).ToString(),
                $"{item.ShortCourseCode ?? "-"} | {item.ShortCourseNameTh}",
                $"{item.TargetCourseCode} | {item.TargetCourseNameTh}",
                catMajor,
                item.TargetCourseCredit.ToString(),
                item.TransferCredits.ToString(),
                item.Status
            ]);
        }).ToList(),
        items.Count,
        Landscape: false);


    private static string DegreeLevelLabel(string value) => value switch
    {
        "BACHELOR" => "ปริญญาตรี",
        "MASTER" => "ปริญญาโท",
        "DOCTORATE" => "ปริญญาเอก",
        _ => value
    };

    internal static string CurriculumTypeLabel(string value) => value switch
    {
        "NEW" => "หลักสูตรใหม่",
        "REVISED" => "หลักสูตรปรับปรุง",
        _ => value
    };

    /// <summary>
    /// The degree as it is awarded, with its major: "วท.บ. (วิทยาการคอมพิวเตอร์)".
    /// A custom degree name that already ends with its field in brackets is kept as it is.
    /// Keep in step with degreeWithMajor in web/src/app/core/utils/labels.ts.
    /// </summary>
    internal static string? DegreeWithMajor(string? degree, string? majorName)
    {
        var name = degree?.Trim();
        if (string.IsNullOrEmpty(name))
            return null;

        var major = MajorNamePrefix.Replace(majorName?.Trim() ?? string.Empty, string.Empty);
        return major.Length == 0 || name.EndsWith(')') ? name : $"{name} ({major})";
    }

    /// <summary>Words some major names start with; a degree carries only the field itself.</summary>
    private static readonly Regex MajorNamePrefix = new(@"^(?:สาขาวิชา|วิชาเอก|แขนงวิชา|สาขา)\s*");

    private static string MajorDegreeText(Curriculum curriculum, Major major)
    {
        var parts = new[]
        {
            DegreeWithMajor(curriculum.DegreeNameTh, major.MajorNameTh),
            DegreeWithMajor(curriculum.DegreeAbbrTh, major.MajorNameTh)
        }.OfType<string>().ToList();

        return parts.Count == 0 ? "-" : string.Join(" | ", parts);
    }

    /// <summary>
    /// Curriculum and degree names, all Thai lines first and then all English lines,
    /// so the two languages never interleave. Missing parts are left out.
    /// The degree is written out once for each major; without majors it is shown on its own.
    /// </summary>
    internal static string CurriculumNameCell(CurriculumReportDto item)
    {
        static string? Degree(string? name, string? abbr) =>
            string.IsNullOrWhiteSpace(name) ? null
            : string.IsNullOrWhiteSpace(abbr) ? name
            : $"{name} ({abbr})";

        // Majors can share a line (no English name, or the field is already in the degree name).
        IEnumerable<string?> Degrees(string? name, string? abbr, Func<MajorReportDto, string?> majorName) =>
            item.Majors.Count == 0
                ? [Degree(name, abbr)]
                : item.Majors
                    .SelectMany(m => new[] { DegreeWithMajor(name, majorName(m)), DegreeWithMajor(abbr, majorName(m)) })
                    .Distinct();

        var degreesTh = Degrees(item.DegreeNameTh, item.DegreeAbbrTh, m => m.MajorNameTh)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select((line, index) => index == 0 ? $"ปริญญา {line}" : line);

        string?[] lines =
        [
            item.CurriculumNameTh,
            .. degreesTh,
            item.CurriculumNameEn,
            .. Degrees(item.DegreeNameEn, item.DegreeAbbrEn, m => m.MajorNameEn)
        ];

        return string.Join("\n", lines.Where(line => !string.IsNullOrWhiteSpace(line)));
    }

    private Task<List<CurriculumReportDto>> AllCurriculums(ReportQueryParams q, CancellationToken ct) =>
        CollectAllPagesAsync(q, GetCurriculumsAsync, ct);

    private Task<List<CourseReportDto>> AllCourses(ReportQueryParams q, CancellationToken ct) =>
        CollectAllPagesAsync(q, GetCoursesAsync, ct);

    private Task<List<ShortCourseReportDto>> AllShortCourses(ReportQueryParams q, CancellationToken ct) =>
        CollectAllPagesAsync(q, GetShortCoursesAsync, ct);

    private Task<List<CurriculumTransferReportDto>> AllTransfers(ReportQueryParams q, CancellationToken ct) =>
        CollectAllPagesAsync(q, GetCurriculumTransfersAsync, ct);

    private Task<List<CreditTransferReportDto>> AllCredits(ReportQueryParams q, CancellationToken ct) =>
        CollectAllPagesAsync(q, GetCreditTransfersAsync, ct);

    /// <summary>Upper bound on rows in one PDF export (200 pages of 100).</summary>
    internal const int MaxExportRows = 20_000;

    /// <summary>
    /// Reads every page of a report for PDF export. Stops on an empty page (rows deleted mid-export,
    /// or a count that does not match the data) and refuses exports above <see cref="MaxExportRows"/>,
    /// so it can never loop forever.
    /// </summary>
    internal static async Task<List<T>> CollectAllPagesAsync<T>(
        ReportQueryParams q,
        Func<ReportQueryParams, CancellationToken, Task<PagedResult<T>>> fetchPage,
        CancellationToken ct)
    {
        var exportQuery = CloneForExport(q);
        var maxPages = MaxExportRows / exportQuery.PageSize;
        var result = new List<T>();

        for (var pageNumber = 1; pageNumber <= maxPages; pageNumber++)
        {
            var page = await fetchPage(exportQuery, ct);

            if (page.TotalCount > MaxExportRows)
                throw new ArgumentException(
                    $"ข้อมูลมีมากเกินกว่าจะส่งออกเป็น PDF ไฟล์เดียว (สูงสุด {MaxExportRows:N0} รายการ) กรุณากรองข้อมูลให้แคบลง");

            if (page.Data.Count == 0)
                break;

            result.AddRange(page.Data);
            if (result.Count >= page.TotalCount)
                break;

            exportQuery.PageIndex++;
        }

        return result;
    }

    private static ReportQueryParams CloneForExport(ReportQueryParams q) => new()
    {
        Search = q.Search,
        Status = q.Status,
        CurriculumId = q.CurriculumId,
        MajorId = q.MajorId,
        MajorMasterId = q.MajorMasterId,
        CourseCategoryId = q.CourseCategoryId,
        Year = q.Year,
        DegreeLevel = q.DegreeLevel,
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
        MajorCode = x.MajorCode,
        MajorNameTh = x.MajorNameTh,
        MajorNameEn = x.MajorNameEn,
        MinTotalCredits = x.MinTotalCredits,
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
        CourseYear = x.CourseYear,
        Credit = x.Credit,
        LectureHours = x.LectureHours,
        PracticeHours = x.PracticeHours,
        SelfStudyHours = x.SelfStudyHours,
        DescriptionTh = x.DescriptionTh,
        DescriptionEn = x.DescriptionEn,
        CourseType = x.CourseType,
        CourseCategoryNameTh = x.CourseCategory.NameTh,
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
