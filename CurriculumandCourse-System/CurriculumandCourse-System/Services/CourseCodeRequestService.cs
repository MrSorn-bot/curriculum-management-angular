using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.CourseCodeRequest;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Services;

public sealed class CourseCodeRequestService : ICourseCodeRequestService
{
    private const string DefaultStatus = "ACTIVE";
    private readonly IGenericRepository<CourseCodeRequest> _requestRepository;
    private readonly IGenericRepository<Course> _courseRepository;
    private readonly IGenericRepository<ComponentCourse> _componentCourseRepository;

    public CourseCodeRequestService(
        IGenericRepository<CourseCodeRequest> requestRepository,
        IGenericRepository<Course> courseRepository,
        IGenericRepository<ComponentCourse> componentCourseRepository)
    {
        _requestRepository = requestRepository;
        _courseRepository = courseRepository;
        _componentCourseRepository = componentCourseRepository;
    }

    /// <summary>
    /// Usage taken automatically from the curriculum structure: one entry per (course, major),
    /// even when the course sits in several component groups of that major.
    /// </summary>
    public async Task<IReadOnlyList<CourseCurriculumUsageDto>> GetCurriculumUsagesAsync(
        int? courseId,
        CancellationToken cancellationToken = default)
    {
        var rows = await _componentCourseRepository.ListAsync<CourseCurriculumUsageDto>(
            new CourseCurriculumUsageSpecification(courseId), cancellationToken);

        return rows
            .DistinctBy(x => (x.CourseId, x.MajorId))
            .OrderBy(x => x.CourseCode)
            .ThenByDescending(x => x.CurriculumYear)
            .ThenBy(x => x.MajorNameTh)
            .ToList();
    }

    public async Task<PagedResult<CourseCodeRequestDto>> GetAllAsync(
        CourseCodeRequestQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);
        var spec = new CourseCodeRequestSpecification(query);
        var data = await _requestRepository.ListAsync<CourseCodeRequestDto>(spec, cancellationToken);
        var totalCount = await _requestRepository.CountAsync(spec, cancellationToken);

        return new PagedResult<CourseCodeRequestDto>
        {
            PageIndex = query.PageIndex < 1 ? 1 : query.PageIndex,
            PageSize = query.PageSize < 1 ? 20 : query.PageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<CourseCodeRequestDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => _requestRepository.FirstOrDefaultAsync<CourseCodeRequestDto>(
            new CourseCodeRequestByIdSpecification(id), cancellationToken);

    public async Task<CourseCodeRequestDto> CreateAsync(
        CreateCourseCodeRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        NormalizeDto(dto);
        Validate(dto.CourseId, dto.RequesterUnit);
        await EnsureCourseExistsAsync(dto.CourseId, cancellationToken);
        await EnsureNotDuplicateAsync(dto.CourseId, dto.RequesterUnit, null, cancellationToken);

        var entity = new CourseCodeRequest
        {
            CourseId = dto.CourseId,
            RequesterUnit = NullIfWhiteSpace(dto.RequesterUnit),
            RequestDate = dto.RequestDate,
            SourceDetail = NullIfWhiteSpace(dto.SourceDetail),
            Status = DefaultStatus,
            Remark = NullIfWhiteSpace(dto.Remark)
        };

        await _requestRepository.AddAsync(entity, cancellationToken);
        await _requestRepository.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(entity.CourseCodeRequestId, cancellationToken))!;
    }

    public async Task<CourseCodeRequestDto?> UpdateAsync(
        int id,
        UpdateCourseCodeRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _requestRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null) return null;

        NormalizeDto(dto);
        Validate(dto.CourseId, dto.RequesterUnit);
        await EnsureCourseExistsAsync(dto.CourseId, cancellationToken);
        await EnsureNotDuplicateAsync(dto.CourseId, dto.RequesterUnit, id, cancellationToken);

        entity.CourseId = dto.CourseId;
        entity.RequesterUnit = NullIfWhiteSpace(dto.RequesterUnit);
        entity.RequestDate = dto.RequestDate;
        entity.SourceDetail = NullIfWhiteSpace(dto.SourceDetail);
        entity.Remark = NullIfWhiteSpace(dto.Remark);

        _requestRepository.Update(entity);
        await _requestRepository.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _requestRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null) return false;
        _requestRepository.Delete(entity);
        await _requestRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureCourseExistsAsync(int courseId, CancellationToken cancellationToken)
    {
        if (await _courseRepository.GetByIdAsync(courseId, cancellationToken) is null)
            throw new ArgumentException($"CourseId '{courseId}' does not exist.");
    }

    private async Task EnsureNotDuplicateAsync(
        int courseId,
        string requesterUnit,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        var duplicate = await _requestRepository.FirstOrDefaultAsync(
            new DuplicateCourseCodeRequestSpecification(courseId, requesterUnit.Trim(), excludeId),
            cancellationToken);
        if (duplicate is not null)
            throw new ArgumentException("This course already has a usage record for the specified unit.");
    }

    private static void Validate(int courseId, string requesterUnit)
    {
        if (courseId <= 0) throw new ArgumentException("CourseId is invalid.");
        if (string.IsNullOrWhiteSpace(requesterUnit)) throw new ArgumentException("RequesterUnit is required.");
    }

    private static void NormalizeQuery(CourseCodeRequestQueryParams query)
    {
        query.Search = NullIfWhiteSpace(query.Search);
        query.Status = NullIfWhiteSpace(query.Status);
        query.Sort = string.IsNullOrWhiteSpace(query.Sort) ? "requestDateDesc" : query.Sort.Trim();
    }

    private static void NormalizeDto(CreateCourseCodeRequestDto dto)
    {
        dto.RequesterUnit = dto.RequesterUnit?.Trim() ?? string.Empty;
    }

    private static void NormalizeDto(UpdateCourseCodeRequestDto dto)
    {
        dto.RequesterUnit = dto.RequesterUnit?.Trim() ?? string.Empty;
    }

    private static string? NullIfWhiteSpace(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
