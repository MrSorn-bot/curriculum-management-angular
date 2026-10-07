using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.LecturerQualification;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SpecLecturerQualification;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Services;

public sealed class LecturerQualificationService : ILecturerQualificationService
{
    private readonly IGenericRepository<LecturerQualification> _lecturerQualificationRepository;
    private readonly IGenericRepository<Lecturer> _lecturerRepository;

    public LecturerQualificationService(
        IGenericRepository<LecturerQualification> lecturerQualificationRepository,
        IGenericRepository<Lecturer> lecturerRepository)
    {
        _lecturerQualificationRepository = lecturerQualificationRepository;
        _lecturerRepository = lecturerRepository;
    }

    public async Task<PagedResult<LecturerQualificationDto>> GetAllAsync(
        LecturerQualificationQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new LecturerQualificationListSpecification(query);
        var data = await _lecturerQualificationRepository.ListAsync<LecturerQualificationDto>(
            spec,
            cancellationToken);

        var totalCount = await _lecturerQualificationRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<LecturerQualificationDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<LecturerQualificationDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new LecturerQualificationByIdSpecification(id);
        return _lecturerQualificationRepository.FirstOrDefaultAsync<LecturerQualificationDto>(
            spec,
            cancellationToken);
    }

    public async Task<LecturerQualificationDto> CreateAsync(
        CreateLecturerQualificationDto dto,
        CancellationToken cancellationToken = default)
    {
        NormalizeDto(dto);
        ValidateDto(
            dto.LecturerId,
            dto.DegreeLevel,
            dto.DegreeNameTh,
            dto.GraduationYear);

        await EnsureLecturerExistsAsync(dto.LecturerId, cancellationToken);
        await EnsureDuplicateNotExistsAsync(
            dto.LecturerId,
            dto.DegreeLevel,
            dto.DegreeNameTh,
            dto.MajorFieldTh,
            dto.UniversityNameTh,
            dto.GraduationYear,
            null,
            cancellationToken);

        var entity = new LecturerQualification
        {
            LecturerId = dto.LecturerId,
            DegreeLevel = dto.DegreeLevel,
            DegreeNameTh = dto.DegreeNameTh,
            DegreeNameEn = NullIfWhiteSpace(dto.DegreeNameEn),
            MajorFieldTh = NullIfWhiteSpace(dto.MajorFieldTh),
            MajorFieldEn = NullIfWhiteSpace(dto.MajorFieldEn),
            UniversityNameTh = NullIfWhiteSpace(dto.UniversityNameTh),
            UniversityNameEn = NullIfWhiteSpace(dto.UniversityNameEn),
            GraduationYear = dto.GraduationYear,
            Remark = NullIfWhiteSpace(dto.Remark)
        };

        await _lecturerQualificationRepository.AddAsync(entity, cancellationToken);
        await _lecturerQualificationRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.QualificationId, cancellationToken))!;
    }

    public async Task<LecturerQualificationDto?> UpdateAsync(
        int id,
        UpdateLecturerQualificationDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _lecturerQualificationRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return null;

        NormalizeDto(dto);
        ValidateDto(
            dto.LecturerId,
            dto.DegreeLevel,
            dto.DegreeNameTh,
            dto.GraduationYear);

        await EnsureLecturerExistsAsync(dto.LecturerId, cancellationToken);
        await EnsureDuplicateNotExistsAsync(
            dto.LecturerId,
            dto.DegreeLevel,
            dto.DegreeNameTh,
            dto.MajorFieldTh,
            dto.UniversityNameTh,
            dto.GraduationYear,
            id,
            cancellationToken);

        entity.LecturerId = dto.LecturerId;
        entity.DegreeLevel = dto.DegreeLevel;
        entity.DegreeNameTh = dto.DegreeNameTh;
        entity.DegreeNameEn = NullIfWhiteSpace(dto.DegreeNameEn);
        entity.MajorFieldTh = NullIfWhiteSpace(dto.MajorFieldTh);
        entity.MajorFieldEn = NullIfWhiteSpace(dto.MajorFieldEn);
        entity.UniversityNameTh = NullIfWhiteSpace(dto.UniversityNameTh);
        entity.UniversityNameEn = NullIfWhiteSpace(dto.UniversityNameEn);
        entity.GraduationYear = dto.GraduationYear;
        entity.Remark = NullIfWhiteSpace(dto.Remark);

        _lecturerQualificationRepository.Update(entity);
        await _lecturerQualificationRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _lecturerQualificationRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return false;

        _lecturerQualificationRepository.Delete(entity);
        await _lecturerQualificationRepository.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task EnsureLecturerExistsAsync(
        int lecturerId,
        CancellationToken cancellationToken)
    {
        var lecturer = await _lecturerRepository.GetByIdAsync(
            lecturerId,
            cancellationToken);

        if (lecturer is null)
        {
            throw new ArgumentException(
                $"LecturerId '{lecturerId}' does not exist.");
        }
    }

    private async Task EnsureDuplicateNotExistsAsync(
        int lecturerId,
        string degreeLevel,
        string degreeNameTh,
        string? majorFieldTh,
        string? universityNameTh,
        short graduationYear,
        int? excludeQualificationId,
        CancellationToken cancellationToken)
    {
        var duplicateSpec = new LecturerQualificationDuplicateSpecification(
            lecturerId,
            degreeLevel,
            degreeNameTh,
            NullIfWhiteSpace(majorFieldTh),
            NullIfWhiteSpace(universityNameTh),
            graduationYear,
            excludeQualificationId);

        var duplicate = await _lecturerQualificationRepository.FirstOrDefaultAsync(
            duplicateSpec,
            cancellationToken);

        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                "ข้อมูลคุณวุฒิการศึกษาของอาจารย์ซ้ำกัน");
        }
    }

    private static void ValidateDto(
        int lecturerId,
        string degreeLevel,
        string degreeNameTh,
        short graduationYear)
    {
        if (lecturerId <= 0)
            throw new ArgumentException("LecturerId is required.");

        if (string.IsNullOrWhiteSpace(degreeLevel))
            throw new ArgumentException("DegreeLevel is required.");

        if (string.IsNullOrWhiteSpace(degreeNameTh))
            throw new ArgumentException("DegreeNameTh is required.");

        if (graduationYear <= 0)
            throw new ArgumentException("GraduationYear is required.");
    }

    private static void NormalizeQuery(LecturerQualificationQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();

        if (!string.IsNullOrWhiteSpace(query.DegreeLevel))
            query.DegreeLevel = query.DegreeLevel.Trim();
    }

    private static void NormalizeDto(CreateLecturerQualificationDto dto)
    {
        dto.DegreeLevel = dto.DegreeLevel?.Trim() ?? string.Empty;
        dto.DegreeNameTh = dto.DegreeNameTh?.Trim() ?? string.Empty;
    }

    private static void NormalizeDto(UpdateLecturerQualificationDto dto)
    {
        dto.DegreeLevel = dto.DegreeLevel?.Trim() ?? string.Empty;
        dto.DegreeNameTh = dto.DegreeNameTh?.Trim() ?? string.Empty;
    }

    private static string? NullIfWhiteSpace(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
