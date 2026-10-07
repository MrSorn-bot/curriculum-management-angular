using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SpecLecturerMajorRole;
using CurriculumManagement.Models;
using CurriculumandCourse_System.Data;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class LecturerMajorRoleService : ILecturerMajorRoleService
{
    private readonly IGenericRepository<LecturerMajorRole> _lecturerMajorRoleRepository;
    private readonly IGenericRepository<Lecturer> _lecturerRepository;
    private readonly IGenericRepository<Major> _majorRepository;
    private readonly ApplicationDbContext _db;

    public LecturerMajorRoleService(
        IGenericRepository<LecturerMajorRole> lecturerMajorRoleRepository,
        IGenericRepository<Lecturer> lecturerRepository,
        IGenericRepository<Major> majorRepository,
        ApplicationDbContext db)
    {
        _lecturerMajorRoleRepository = lecturerMajorRoleRepository;
        _lecturerRepository = lecturerRepository;
        _majorRepository = majorRepository;
        _db = db;
    }

    public async Task<PagedResult<LecturerMajorRoleDto>> GetAllAsync(
        LecturerMajorRoleQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new LecturerMajorRoleListSpecification(query);
        var data = await _lecturerMajorRoleRepository.ListAsync<LecturerMajorRoleDto>(
            spec,
            cancellationToken);

        var totalCount = await _lecturerMajorRoleRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<LecturerMajorRoleDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<LecturerMajorRoleDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new LecturerMajorRoleByIdSpecification(id);
        return _lecturerMajorRoleRepository.FirstOrDefaultAsync<LecturerMajorRoleDto>(
            spec,
            cancellationToken);
    }

    public async Task<LecturerMajorRoleDto> CreateAsync(
        CreateLecturerMajorRoleDto dto,
        CancellationToken cancellationToken = default)
    {
        NormalizeDto(dto);
        ValidateDto(
            dto.LecturerId,
            dto.MajorId,
            dto.RoleType,
            dto.StartDate);

        await EnsureLecturerExistsAsync(dto.LecturerId, cancellationToken);
        await EnsureMajorExistsAsync(dto.MajorId, cancellationToken);
        await EnsureDuplicateNotExistsAsync(
            dto.LecturerId,
            dto.MajorId,
            dto.RoleType,
            dto.StartDate,
            null,
            cancellationToken);

        var entity = new LecturerMajorRole
        {
            LecturerId = dto.LecturerId,
            MajorId = dto.MajorId,
            RoleType = dto.RoleType,
            StartDate = dto.StartDate,
            Remark = NullIfWhiteSpace(dto.Remark),
            SortOrder = await SortOrderManager.NextAsync(_db.LecturerMajorRoles.Where(x => x.MajorId == dto.MajorId), x => x.SortOrder, cancellationToken)
        };

        await _lecturerMajorRoleRepository.AddAsync(entity, cancellationToken);
        await _lecturerMajorRoleRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.LecturerMajorRoleId, cancellationToken))!;
    }

    public async Task<LecturerMajorRoleDto?> UpdateAsync(
        int id,
        UpdateLecturerMajorRoleDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _lecturerMajorRoleRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return null;

        NormalizeDto(dto);
        ValidateDto(
            dto.LecturerId,
            dto.MajorId,
            dto.RoleType,
            dto.StartDate);

        await EnsureLecturerExistsAsync(dto.LecturerId, cancellationToken);
        await EnsureMajorExistsAsync(dto.MajorId, cancellationToken);
        await EnsureDuplicateNotExistsAsync(
            dto.LecturerId,
            dto.MajorId,
            dto.RoleType,
            dto.StartDate,
            id,
            cancellationToken);

        entity.LecturerId = dto.LecturerId;
        entity.MajorId = dto.MajorId;
        entity.RoleType = dto.RoleType;
        entity.StartDate = dto.StartDate;
        entity.Remark = NullIfWhiteSpace(dto.Remark);

        _lecturerMajorRoleRepository.Update(entity);
        await _lecturerMajorRoleRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _lecturerMajorRoleRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (entity is null)
            return false;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var scope = _db.LecturerMajorRoles.Where(x => x.MajorId == entity.MajorId);
        _lecturerMajorRoleRepository.Delete(entity);
        await _lecturerMajorRoleRepository.SaveChangesAsync(cancellationToken);
        await SortOrderManager.NormalizeAfterDeleteAsync(_db, scope, x => x.SortOrder, (x, value) => x.SortOrder = value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task ReorderAsync(int id, ReorderRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _db.LecturerMajorRoles.SingleOrDefaultAsync(x => x.LecturerMajorRoleId == id, cancellationToken) ?? throw new KeyNotFoundException();
        await SortOrderManager.ReorderAsync(_db, _db.LecturerMajorRoles.Where(x => x.MajorId == entity.MajorId), entity, x => x.SortOrder, (x, value) => x.SortOrder = value, request.NewOrder, cancellationToken);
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

    private async Task EnsureMajorExistsAsync(
        int majorId,
        CancellationToken cancellationToken)
    {
        var major = await _majorRepository.GetByIdAsync(
            majorId,
            cancellationToken);

        if (major is null)
        {
            throw new ArgumentException(
                $"MajorId '{majorId}' does not exist.");
        }
    }

    private async Task EnsureDuplicateNotExistsAsync(
        int lecturerId,
        int majorId,
        string roleType,
        DateOnly startDate,
        int? excludeLecturerMajorRoleId,
        CancellationToken cancellationToken)
    {
        var duplicateSpec = new LecturerMajorRoleDuplicateSpecification(
            lecturerId,
            majorId,
            roleType,
            startDate,
            excludeLecturerMajorRoleId);

        var duplicate = await _lecturerMajorRoleRepository.FirstOrDefaultAsync(
            duplicateSpec,
            cancellationToken);

        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                "ข้อมูลบทบาทอาจารย์ในสาขานี้ซ้ำกัน");
        }
    }

    private static void ValidateDto(
        int lecturerId,
        int majorId,
        string roleType,
        DateOnly startDate)
    {
        if (lecturerId <= 0)
            throw new ArgumentException("LecturerId must be greater than 0.");

        if (majorId <= 0)
            throw new ArgumentException("MajorId must be greater than 0.");

        if (string.IsNullOrWhiteSpace(roleType))
            throw new ArgumentException("RoleType is required.");

        if (startDate == default)
            throw new ArgumentException("StartDate is required.");

    }

    private static void NormalizeQuery(LecturerMajorRoleQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();

        if (!string.IsNullOrWhiteSpace(query.RoleType))
            query.RoleType = query.RoleType.Trim();
    }

    private static void NormalizeDto(CreateLecturerMajorRoleDto dto)
    {
        dto.RoleType = dto.RoleType?.Trim() ?? string.Empty;
    }

    private static void NormalizeDto(UpdateLecturerMajorRoleDto dto)
    {
        dto.RoleType = dto.RoleType?.Trim() ?? string.Empty;
    }

    private static string? NullIfWhiteSpace(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
