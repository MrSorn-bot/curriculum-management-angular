using Core.Interfaces;
using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Course;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SpecCourse;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class CourseService : ICourseService
{
    private readonly IGenericRepository<Course> _courseRepository;
    private readonly IGenericRepository<CourseCategory> _courseCategoryRepository;
    private readonly IGenericRepository<ComponentCourse> _componentCourseRepository;
    private readonly ApplicationDbContext _db;

    public CourseService(
        IGenericRepository<Course> courseRepository,
        IGenericRepository<CourseCategory> courseCategoryRepository,
        IGenericRepository<ComponentCourse> componentCourseRepository,
        ApplicationDbContext db)
    {
        _courseRepository = courseRepository;
        _courseCategoryRepository = courseCategoryRepository;
        _componentCourseRepository = componentCourseRepository;
        _db = db;
    }

    private const byte RegularCourse = 0;
    private const byte ShortCourse = 1;

    /// <summary>Where a course is referenced; drives both the type-change and delete guards.</summary>
    private sealed record CourseUsage(
        bool InStructure,
        bool AsShortTransferSource,
        bool AsShortTransferTarget,
        bool InCurriculumTransfer,
        bool HasCodeRequests);

    private async Task<CourseUsage> GetUsageAsync(int courseId, CancellationToken ct) => new(
        await _db.ComponentCourses.AnyAsync(x => x.CourseId == courseId, ct),
        await _db.ShortCourseTransfers.AnyAsync(x => x.SourceCourseId == courseId, ct),
        await _db.ShortCourseTransfers.AnyAsync(x => x.TargetCourseId == courseId, ct),
        await _db.CurriculumTransferCourses.AnyAsync(x => x.OldCourseId == courseId || x.NewCourseId == courseId, ct),
        await _db.CourseCodeRequests.AnyAsync(x => x.CourseId == courseId, ct));

    /// <summary>
    /// A3: the type of a course already in use must stay compatible with every place that uses it.
    /// Structures and curriculum transfers hold regular/internship courses only, short-course
    /// transfers need a short-course source and a regular target.
    /// </summary>
    private async Task EnsureCourseTypeChangeAllowedAsync(int courseId, byte newType, CancellationToken ct)
    {
        var usage = await GetUsageAsync(courseId, ct);
        var conflicts = new List<string>();

        if (newType == ShortCourse && usage.InStructure)
            conflicts.Add("โครงสร้างหลักสูตร (ห้ามมีหลักสูตรระยะสั้น)");
        if (newType == ShortCourse && usage.InCurriculumTransfer)
            conflicts.Add("การเทียบโอนระหว่างหลักสูตร (ห้ามมีหลักสูตรระยะสั้น)");
        if (newType != ShortCourse && usage.AsShortTransferSource)
            conflicts.Add("การเทียบโอนหลักสูตรระยะสั้น ในฐานะรายวิชาต้นทาง (ต้องเป็นหลักสูตรระยะสั้น)");
        if (newType != RegularCourse && usage.AsShortTransferTarget)
            conflicts.Add("การเทียบโอนหลักสูตรระยะสั้น ในฐานะรายวิชาปลายทาง (ต้องเป็นรายวิชาปกติ)");

        if (conflicts.Count > 0)
            throw new InvalidOperationException(
                "ไม่สามารถเปลี่ยนประเภทรายวิชาได้ เพราะรายวิชานี้ถูกใช้งานอยู่ใน: " + string.Join(", ", conflicts));
    }

    public async Task<PagedResult<CourseDto>> GetAllAsync(
        CourseQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var searchedCourseId = int.TryParse(query.Search, out var courseId) ? courseId : (int?)null;
        var spec = new CourseListSpecification(query, searchedCourseId);

        var data = await _courseRepository.ListAsync<CourseDto>(
            spec,
            cancellationToken);

        var totalCount = await _courseRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<CourseDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<CourseDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new CourseByIdSpecification(id);

        return _courseRepository.FirstOrDefaultAsync<CourseDto>(
            spec,
            cancellationToken);
    }

    public async Task<CourseDto> CreateAsync(
        CreateCourseDto dto,
        CancellationToken cancellationToken = default)
    {
        NormalizeDto(dto);

        ValidateDto(
            dto.CourseCategoryId,
            dto.CourseCode,
            dto.CourseNameTh,
            dto.CourseYear,
            dto.Credit,
            dto.LectureHours,
            dto.PracticeHours,
            dto.SelfStudyHours,
            dto.Status,
            dto.CourseType);

        await EnsureCourseCategoryExistsAsync(
            dto.CourseCategoryId,
            cancellationToken);

        if (dto.CourseCode is not null)
            await EnsureCourseCodeAvailableAsync(dto.CourseCode, dto.CourseYear, null, cancellationToken);

        var hours = NormalizeHours(dto.CourseType, dto.LectureHours, dto.PracticeHours, dto.SelfStudyHours);

        var entity = new Course
        {
            CourseCategoryId = dto.CourseCategoryId,

            CourseCode = dto.CourseCode,
            CourseNameTh = dto.CourseNameTh,
            CourseNameEn = NullIfWhiteSpace(dto.CourseNameEn),
            CourseYear = dto.CourseYear,

            Credit = dto.Credit,
            LectureHours = hours.Lecture,
            PracticeHours = hours.Practice,
            SelfStudyHours = hours.SelfStudy,

            DescriptionTh = NullIfWhiteSpace(dto.DescriptionTh),
            DescriptionEn = NullIfWhiteSpace(dto.DescriptionEn),

            Status = dto.Status,
            CourseType = dto.CourseType
        };

        await _courseRepository.AddAsync(entity, cancellationToken);
        await _courseRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.CourseId, cancellationToken))!;
    }

    public async Task<CourseDto?> UpdateAsync(
        int id,
        UpdateCourseDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _courseRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return null;

        NormalizeDto(dto);

        ValidateDto(
            dto.CourseCategoryId,
            dto.CourseCode,
            dto.CourseNameTh,
            dto.CourseYear,
            dto.Credit,
            dto.LectureHours,
            dto.PracticeHours,
            dto.SelfStudyHours,
            dto.Status,
            dto.CourseType);

        await EnsureCourseCategoryExistsAsync(
            dto.CourseCategoryId,
            cancellationToken);

        if (dto.CourseCode is not null)
            await EnsureCourseCodeAvailableAsync(dto.CourseCode, dto.CourseYear, id, cancellationToken);

        if (entity.CourseType != dto.CourseType)
            await EnsureCourseTypeChangeAllowedAsync(id, dto.CourseType, cancellationToken);

        entity.CourseCategoryId = dto.CourseCategoryId;

        entity.CourseCode = dto.CourseCode;
        entity.CourseNameTh = dto.CourseNameTh;
        entity.CourseNameEn = NullIfWhiteSpace(dto.CourseNameEn);
        entity.CourseYear = dto.CourseYear;

        entity.Credit = dto.Credit;
        (entity.LectureHours, entity.PracticeHours, entity.SelfStudyHours) =
            NormalizeHours(dto.CourseType, dto.LectureHours, dto.PracticeHours, dto.SelfStudyHours);

        entity.DescriptionTh = NullIfWhiteSpace(dto.DescriptionTh);
        entity.DescriptionEn = NullIfWhiteSpace(dto.DescriptionEn);

        entity.Status = dto.Status;
        entity.CourseType = dto.CourseType;

        _courseRepository.Update(entity);
        await _courseRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _courseRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return false;

        // A4: check every table that references a course, so the user gets a clear Thai
        // message instead of a foreign-key error from the database.
        var usage = await GetUsageAsync(id, cancellationToken);
        var usedIn = new List<string>();
        if (usage.InStructure) usedIn.Add("โครงสร้างหลักสูตร");
        if (usage.AsShortTransferSource || usage.AsShortTransferTarget) usedIn.Add("การเทียบโอนหลักสูตรระยะสั้น");
        if (usage.InCurriculumTransfer) usedIn.Add("การเทียบโอนระหว่างหลักสูตร");
        if (usage.HasCodeRequests) usedIn.Add("คำขอรหัสวิชา");

        if (usedIn.Count > 0)
        {
            throw new InvalidOperationException(
                "ไม่สามารถลบรายวิชานี้ได้ เพราะมีการใช้งานอยู่ใน: " + string.Join(", ", usedIn));
        }

        _courseRepository.Delete(entity);
        await _courseRepository.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task EnsureCourseCategoryExistsAsync(
        int courseCategoryId,
        CancellationToken cancellationToken)
    {
        if (courseCategoryId <= 0)
            throw new ArgumentException("CourseCategoryId is required.");

        var category = await _courseCategoryRepository.GetByIdAsync(
            courseCategoryId,
            cancellationToken);

        if (category is null)
        {
            throw new ArgumentException(
                $"CourseCategoryId '{courseCategoryId}' does not exist.");
        }
    }

    private async Task EnsureCourseCodeAvailableAsync(
        string courseCode,
        int? courseYear,
        int? excludeCourseId,
        CancellationToken cancellationToken)
    {
        var duplicateSpec = new CourseDuplicateSpecification(
            courseCode,
            courseYear,
            excludeCourseId);

        var duplicate = await _courseRepository.FirstOrDefaultAsync(
            duplicateSpec,
            cancellationToken);

        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"CourseCode '{courseCode}' already exists for the specified CourseYear.");
        }
    }

    private static void ValidateDto(
        int courseCategoryId,
        string? courseCode,
        string courseNameTh,
        int? courseYear,
        int credit,
        int lectureHours,
        int practiceHours,
        int selfStudyHours,
        string status,
        byte courseType)
    {
        if (courseCategoryId <= 0)
            throw new ArgumentException("CourseCategoryId is required.");

        if (string.IsNullOrWhiteSpace(courseCode))
            throw new ArgumentException("CourseCode is required.");

        if (courseType == 1 && courseCode is "0" or "1" or "2")
            throw new ArgumentException("ห้ามใช้รหัสชั่วคราว 0, 1 หรือ 2 สำหรับหลักสูตรระยะสั้น");

        if (string.IsNullOrWhiteSpace(courseNameTh))
            throw new ArgumentException("CourseNameTh is required.");

        if (courseYear.HasValue && (courseYear.Value < 2400 || courseYear.Value > 2700))
            throw new ArgumentException("CourseYear must be between 2400 and 2700 when supplied.");

        if (credit < 0)
            throw new ArgumentException("Credit cannot be negative.");

        if (courseType == 1 && credit != 0)
            throw new ArgumentException("Credit must be 0 for short courses.");

        if (lectureHours < 0)
            throw new ArgumentException("LectureHours cannot be negative.");

        if (practiceHours < 0)
            throw new ArgumentException("PracticeHours cannot be negative.");

        if (selfStudyHours < 0)
            throw new ArgumentException("SelfStudyHours cannot be negative.");

        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("Status is required.");

        if (courseType is not (0 or 1 or 2))
            throw new ArgumentException("CourseType must be 0 (ปกติ), 1 (ระยะสั้น) or 2 (ฝึกงาน).");
    }

    private static void NormalizeQuery(CourseQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();

        if (!string.IsNullOrWhiteSpace(query.Status))
            query.Status = query.Status.Trim();

        if (query.CourseYear.HasValue && (query.CourseYear.Value < 2400 || query.CourseYear.Value > 2700))
            throw new ArgumentException("CourseYear must be between 2400 and 2700 when supplied.");

    }

    /// <summary>
    /// Internships record a single hour count, stored as PracticeHours.
    /// </summary>
    private static (int Lecture, int Practice, int SelfStudy) NormalizeHours(
        byte courseType,
        int lectureHours,
        int practiceHours,
        int selfStudyHours)
    {
        if (courseType != 2)
            return (lectureHours, practiceHours, selfStudyHours);

        return (0, lectureHours + practiceHours + selfStudyHours, 0);
    }

    private static void NormalizeDto(CreateCourseDto dto)
    {
        dto.CourseCode = NullIfWhiteSpace(dto.CourseCode);
        dto.CourseNameTh = dto.CourseNameTh?.Trim() ?? string.Empty;
        dto.Status = dto.Status?.Trim() ?? string.Empty;
    }

    private static void NormalizeDto(UpdateCourseDto dto)
    {
        dto.CourseCode = NullIfWhiteSpace(dto.CourseCode);
        dto.CourseNameTh = dto.CourseNameTh?.Trim() ?? string.Empty;
        dto.Status = dto.Status?.Trim() ?? string.Empty;
    }

    private static string? NullIfWhiteSpace(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
