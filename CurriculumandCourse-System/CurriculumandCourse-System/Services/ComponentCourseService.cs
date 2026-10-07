using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ComponentCourse;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SpecComponentCourse;
using CurriculumandCourse_System.Data;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class ComponentCourseService : IComponentCourseService
{
    private readonly IGenericRepository<ComponentCourse> _componentCourseRepository;
    private readonly IGenericRepository<ComponentGroup> _componentGroupRepository;
    private readonly IGenericRepository<Course> _courseRepository;
    private readonly ApplicationDbContext _db;

    public ComponentCourseService(
        IGenericRepository<ComponentCourse> componentCourseRepository,
        IGenericRepository<ComponentGroup> componentGroupRepository,
        IGenericRepository<Course> courseRepository,
        ApplicationDbContext db)
    {
        _componentCourseRepository = componentCourseRepository;
        _componentGroupRepository = componentGroupRepository;
        _courseRepository = courseRepository;
        _db = db;
    }

    public async Task<PagedResult<ComponentCourseDto>> GetAllAsync(
        ComponentCourseQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new ComponentCourseListSpecification(query);
        var data = await _componentCourseRepository.ListAsync<ComponentCourseDto>(
            spec,
            cancellationToken);

        var totalCount = await _componentCourseRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<ComponentCourseDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<ComponentCourseDto?> GetByKeyAsync(
        int componentGroupId,
        int courseId,
        CancellationToken cancellationToken = default)
    {
        var spec = new ComponentCourseByKeyDtoSpecification(
            componentGroupId,
            courseId);

        return _componentCourseRepository.FirstOrDefaultAsync<ComponentCourseDto>(
            spec,
            cancellationToken);
    }

    public async Task<ComponentCourseDto> CreateAsync(
        CreateComponentCourseDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(dto.ComponentGroupId, dto.CourseId);

        var (_, course) = await EnsureReferencesExistAsync(
            dto.ComponentGroupId,
            dto.CourseId,
            cancellationToken);

        var isFreeElective = await _db.ComponentGroups
            .Where(x => x.ComponentGroupId == dto.ComponentGroupId)
            .Select(x => x.GroupType.ComponentType.IsFreeElective)
            .SingleAsync(cancellationToken);

        if (isFreeElective)
            throw new InvalidOperationException("Free-elective categories do not accept courses.");

        if (course.CourseType != 0)
            throw new ArgumentException("Only normal courses (CourseType = 0) can be added to a component group.");

        var duplicateSpec = new ComponentCourseByKeySpecification(
            dto.ComponentGroupId,
            dto.CourseId);

        var duplicate = await _componentCourseRepository.FirstOrDefaultAsync(
            duplicateSpec,
            cancellationToken);

        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                "รายวิชานี้อยู่ในกลุ่มวิชาที่ระบุแล้ว");
        }

        var entity = new ComponentCourse
        {
            ComponentGroupId = dto.ComponentGroupId,
            CourseId = dto.CourseId,
        };

        await _componentCourseRepository.AddAsync(entity, cancellationToken);
        await _componentCourseRepository.SaveChangesAsync(cancellationToken);

        return (await GetByKeyAsync(
            entity.ComponentGroupId,
            entity.CourseId,
            cancellationToken))!;
    }

    public async Task<bool> DeleteAsync(
        int componentGroupId,
        int courseId,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(componentGroupId, courseId);

        var spec = new ComponentCourseByKeySpecification(
            componentGroupId,
            courseId);

        var entity = await _componentCourseRepository.FirstOrDefaultAsync(
            spec,
            cancellationToken);

        if (entity is null)
            return false;

        _componentCourseRepository.Delete(entity);
        await _componentCourseRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<(ComponentGroup ComponentGroup, Course Course)> EnsureReferencesExistAsync(
        int componentGroupId,
        int courseId,
        CancellationToken cancellationToken)
    {
        var componentGroup = await _componentGroupRepository.GetByIdAsync(
            componentGroupId,
            cancellationToken);

        if (componentGroup is null)
        {
            throw new ArgumentException(
                $"ComponentGroupId '{componentGroupId}' does not exist.");
        }

        var course = await _courseRepository.GetByIdAsync(
            courseId,
            cancellationToken);

        if (course is null)
        {
            throw new ArgumentException(
                $"CourseId '{courseId}' does not exist.");
        }

        return (componentGroup, course);
    }

    private static void ValidateIds(int componentGroupId, int courseId)
    {
        if (componentGroupId <= 0)
            throw new ArgumentException("ComponentGroupId must be greater than 0.");

        if (courseId <= 0)
            throw new ArgumentException("CourseId must be greater than 0.");
    }

    private static void NormalizeQuery(ComponentCourseQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();

        if (!string.IsNullOrWhiteSpace(query.Status))
            query.Status = query.Status.Trim();

        if (query.CourseYear.HasValue && (query.CourseYear.Value < 2400 || query.CourseYear.Value > 2700))
            throw new ArgumentException("CourseYear must be between 2400 and 2700 when supplied.");

    }
}
