using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Lecturer;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.SpecLecturer;
using CurriculumManagement.Models;
using CurriculumandCourse_System.Specifications.SpecLecturerQualification;
using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;
using CurriculumandCourse_System.Models.DTOs.LecturerQualification;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class LecturerService : ILecturerService
{
    private readonly IGenericRepository<Lecturer> _lecturerRepository;
    private readonly IGenericRepository<LecturerMajorRole> _lecturerMajorRoleRepository;
    private readonly IGenericRepository<LecturerQualification> _lecturerQualificationRepository;
    private readonly ApplicationDbContext _db;
    private readonly IFileUpload _fileUpload;

    private const string ImageFolder = "uploads/lecturers";
    private const long MaxImageFileSize = 5L * 1024L * 1024L;
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    public LecturerService(
        IGenericRepository<Lecturer> lecturerRepository,
        IGenericRepository<LecturerMajorRole> lecturerMajorRoleRepository,
        IGenericRepository<LecturerQualification> lecturerQualificationRepository,
        ApplicationDbContext db,
        IFileUpload fileUpload)
    {
        _lecturerRepository = lecturerRepository;
        _lecturerMajorRoleRepository = lecturerMajorRoleRepository;
        _lecturerQualificationRepository = lecturerQualificationRepository;
        _db = db;
        _fileUpload = fileUpload;
    }

    public async Task<PagedResult<LecturerDto>> GetAllAsync(
        LecturerQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new LecturerListSpecification(query);
        var data = await _lecturerRepository.ListAsync<LecturerDto>(
            spec,
            cancellationToken);

        var totalCount = await _lecturerRepository.CountAsync(
            spec,
            cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<LecturerDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<LecturerDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new LecturerByIdSpecification(id);
        return _lecturerRepository.FirstOrDefaultAsync<LecturerDto>(
            spec,
            cancellationToken);
    }

    public async Task<LecturerDetailDto?> GetDetailAsync(int id, CancellationToken cancellationToken = default)
    {
        var lecturer = await _db.Lecturers.AsNoTracking()
            .Include(x => x.Qualifications)
            .Include(x => x.LecturerMajorRoles).ThenInclude(x => x.Major).ThenInclude(x => x.Curriculum)
            .FirstOrDefaultAsync(x => x.LecturerId == id, cancellationToken);
        return lecturer is null ? null : ToDetailDto(lecturer);
    }

    public async Task<LecturerDetailDto> CreateAggregateAsync(SaveLecturerAggregateDto dto, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            ValidateAggregate(dto);
            await ValidateMajorRolesAsync(dto.MajorRoles, cancellationToken);
            var lecturer = ApplyLecturer(new Lecturer(), dto);
            _db.Lecturers.Add(lecturer);
            await _db.SaveChangesAsync(cancellationToken);
            await ReplaceChildrenAsync(lecturer, dto, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (await GetDetailAsync(lecturer.LecturerId, cancellationToken))!;
        }
        catch { await transaction.RollbackAsync(cancellationToken); throw; }
    }

    public async Task<LecturerDetailDto?> UpdateAggregateAsync(int id, SaveLecturerAggregateDto dto, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var lecturer = await _db.Lecturers.Include(x => x.Qualifications).Include(x => x.LecturerMajorRoles)
                .FirstOrDefaultAsync(x => x.LecturerId == id, cancellationToken);
            if (lecturer is null) { await transaction.RollbackAsync(cancellationToken); return null; }

            ValidateAggregate(dto);
            await ValidateMajorRolesAsync(dto.MajorRoles, cancellationToken);
            ApplyLecturer(lecturer, dto);
            _db.LecturerQualifications.RemoveRange(lecturer.Qualifications);
            _db.LecturerMajorRoles.RemoveRange(lecturer.LecturerMajorRoles);
            await _db.SaveChangesAsync(cancellationToken);
            await ReplaceChildrenAsync(lecturer, dto, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return await GetDetailAsync(id, cancellationToken);
        }
        catch { await transaction.RollbackAsync(cancellationToken); throw; }
    }

    public async Task<LecturerDto> CreateAsync(
        CreateLecturerDto dto,
        CancellationToken cancellationToken = default)
    {
        NormalizeDto(dto);
        ValidateDto(dto.LecturerNameTh, dto.Status);
        await EnsureNoDuplicateLecturerAsync(dto.LecturerNameTh, dto.LecturerNameEn, dto.Email, null, cancellationToken);

        var entity = new Lecturer
        {
            PrefixTh = NullIfWhiteSpace(dto.PrefixTh),
            LecturerNameTh = dto.LecturerNameTh,
            LecturerNameEn = NullIfWhiteSpace(dto.LecturerNameEn),
            Position = NullIfWhiteSpace(dto.Position),
            AcademicRank = NullIfWhiteSpace(dto.AcademicRank),
            Email = NullIfWhiteSpace(dto.Email),
            Phone = NullIfWhiteSpace(dto.Phone),
            Status = dto.Status
        };

        await _lecturerRepository.AddAsync(entity, cancellationToken);
        await _lecturerRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.LecturerId, cancellationToken))!;
    }

    public async Task<LecturerDetailDto> CreateForMajorAsync(
        int majorId,
        CreateLecturerForMajorDto dto,
        CancellationToken cancellationToken = default)
    {
        NormalizeDto(dto);
        ValidateDto(dto.LecturerNameTh, dto.Status);
        if (majorId <= 0) throw new ArgumentException("MajorId is required.");
        if (string.IsNullOrWhiteSpace(dto.RoleType)) throw new ArgumentException("RoleType is required.");
        if (dto.StartDate == default) throw new ArgumentException("StartDate is required.");
        if (!await _db.Majors.AnyAsync(x => x.MajorId == majorId, cancellationToken))
            throw new ArgumentException("The selected major does not exist.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await EnsureNoDuplicateLecturerAsync(dto.LecturerNameTh, dto.LecturerNameEn, dto.Email, null, cancellationToken);
            var lecturer = new Lecturer {
                PrefixTh = NullIfWhiteSpace(dto.PrefixTh), LecturerNameTh = dto.LecturerNameTh,
                LecturerNameEn = NullIfWhiteSpace(dto.LecturerNameEn), Position = NullIfWhiteSpace(dto.Position),
                AcademicRank = NullIfWhiteSpace(dto.AcademicRank), Email = NullIfWhiteSpace(dto.Email),
                Phone = NullIfWhiteSpace(dto.Phone), Status = dto.Status
            };
            _db.Lecturers.Add(lecturer);
            await _db.SaveChangesAsync(cancellationToken);
            _db.LecturerMajorRoles.Add(new LecturerMajorRole {
                LecturerId = lecturer.LecturerId, MajorId = majorId, RoleType = dto.RoleType.Trim(),
                StartDate = dto.StartDate, Remark = NullIfWhiteSpace(dto.Remark),
                SortOrder = await SortOrderManager.NextAsync(_db.LecturerMajorRoles.Where(x => x.MajorId == majorId), x => x.SortOrder, cancellationToken)
            });
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (await GetDetailAsync(lecturer.LecturerId, cancellationToken))!;
        }
        catch { await transaction.RollbackAsync(cancellationToken); throw; }
    }

    public async Task<LecturerDto?> UpdateAsync(
        int id,
        UpdateLecturerDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _lecturerRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        NormalizeDto(dto);
        ValidateDto(dto.LecturerNameTh, dto.Status);
        await EnsureNoDuplicateLecturerAsync(dto.LecturerNameTh, dto.LecturerNameEn, dto.Email, id, cancellationToken);

        entity.PrefixTh = NullIfWhiteSpace(dto.PrefixTh);
        entity.LecturerNameTh = dto.LecturerNameTh;
        entity.LecturerNameEn = NullIfWhiteSpace(dto.LecturerNameEn);
        entity.Position = NullIfWhiteSpace(dto.Position);
        entity.AcademicRank = NullIfWhiteSpace(dto.AcademicRank);
        entity.Email = NullIfWhiteSpace(dto.Email);
        entity.Phone = NullIfWhiteSpace(dto.Phone);
        entity.Status = dto.Status;

        _lecturerRepository.Update(entity);
        await _lecturerRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _lecturerRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return false;

        var roleSpec = new LecturerMajorRoleUsingLecturerSpecification(id);
        var role = await _lecturerMajorRoleRepository.FirstOrDefaultAsync(
            roleSpec,
            cancellationToken);

        if (role is not null)
        {
            throw new InvalidOperationException(
                "ไม่สามารถลบอาจารย์ได้ เพราะมีข้อมูลบทบาทอาจารย์ในสาขาวิชาอยู่");
        }

        var qualificationSpec = new LecturerQualificationUsingLecturerSpecification(id);
        var qualification = await _lecturerQualificationRepository.FirstOrDefaultAsync(
            qualificationSpec,
            cancellationToken);

        if (qualification is not null)
        {
            throw new InvalidOperationException(
                "ไม่สามารถลบอาจารย์ได้ เพราะมีข้อมูลคุณวุฒิการศึกษาอยู่");
        }

        var imagePath = entity.ImagePath;
        _lecturerRepository.Delete(entity);
        await _lecturerRepository.SaveChangesAsync(cancellationToken);
        TryDeletePhysicalFile(imagePath);
        return true;
    }

    public async Task<LecturerDto?> UploadImageAsync(
        int id,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        ValidateImageFile(file);

        var entity = await _db.Lecturers.FirstOrDefaultAsync(x => x.LecturerId == id, cancellationToken);
        if (entity is null)
            return null;

        var uploadedPath = await _fileUpload.UploadFileAsync(file, ImageFolder, cancellationToken);
        var previousPath = entity.ImagePath;
        try
        {
            entity.ImagePath = uploadedPath;
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            TryDeletePhysicalFile(uploadedPath);
            throw;
        }

        TryDeletePhysicalFile(previousPath);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<LecturerDto?> DeleteImageAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.Lecturers.FirstOrDefaultAsync(x => x.LecturerId == id, cancellationToken);
        if (entity is null)
            return null;

        var previousPath = entity.ImagePath;
        if (previousPath is not null)
        {
            entity.ImagePath = null;
            await _db.SaveChangesAsync(cancellationToken);
            TryDeletePhysicalFile(previousPath);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    private static void ValidateImageFile(IFormFile? file)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException("กรุณาเลือกไฟล์รูปภาพ");

        if (file.Length > MaxImageFileSize)
            throw new ArgumentException("ไฟล์รูปภาพต้องมีขนาดไม่เกิน 5 MB");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(extension))
            throw new ArgumentException("รองรับเฉพาะไฟล์รูปภาพ .jpg, .jpeg, .png, .webp, .gif");

        if (!FileSignature.IsImage(file, extension))
            throw new ArgumentException("เนื้อหาไฟล์ไม่ตรงกับนามสกุลรูปภาพ กรุณาเลือกไฟล์รูปภาพที่ถูกต้อง");
    }

    private void TryDeletePhysicalFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            _fileUpload.DeleteFile(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            // The database row is already updated; an orphaned file is harmless.
        }
    }

    private static void ValidateDto(
        string lecturerNameTh,
        string status)
    {
        if (string.IsNullOrWhiteSpace(lecturerNameTh))
            throw new ArgumentException("LecturerNameTh is required.");

        if (string.IsNullOrWhiteSpace(status))
            throw new ArgumentException("Status is required.");
    }

    private static void NormalizeQuery(LecturerQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();

        if (!string.IsNullOrWhiteSpace(query.Status))
            query.Status = query.Status.Trim();

        if (!string.IsNullOrWhiteSpace(query.Position))
            query.Position = query.Position.Trim();

        if (!string.IsNullOrWhiteSpace(query.AcademicRank))
            query.AcademicRank = query.AcademicRank.Trim();
    }

    private static void NormalizeDto(CreateLecturerDto dto)
    {
        dto.LecturerNameTh = dto.LecturerNameTh?.Trim() ?? string.Empty;
        dto.Status = dto.Status?.Trim() ?? string.Empty;
    }

    private static void NormalizeDto(UpdateLecturerDto dto)
    {
        dto.LecturerNameTh = dto.LecturerNameTh?.Trim() ?? string.Empty;
        dto.Status = dto.Status?.Trim() ?? string.Empty;
    }

    private static string? NullIfWhiteSpace(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task EnsureNoDuplicateLecturerAsync(string nameTh, string? nameEn, string? email, int? excludeId, CancellationToken cancellationToken)
    {
        var normalizedEmail = NullIfWhiteSpace(email);
        var normalizedThaiName = nameTh.Trim();
        var normalizedEnglishName = NullIfWhiteSpace(nameEn);
        var duplicate = await _db.Lecturers.AnyAsync(x =>
            (!excludeId.HasValue || x.LecturerId != excludeId.Value) &&
            ((normalizedEmail != null && x.Email != null && x.Email.ToLower() == normalizedEmail.ToLower()) ||
             (x.LecturerNameTh == normalizedThaiName && x.LecturerNameEn == normalizedEnglishName)), cancellationToken);
        if (duplicate)
            throw new InvalidOperationException("An equivalent lecturer already exists. Search and reuse the existing lecturer instead.");
    }

    private static Lecturer ApplyLecturer(Lecturer entity, SaveLecturerAggregateDto dto)
    {
        entity.PrefixTh = NullIfWhiteSpace(dto.PrefixTh);
        entity.LecturerNameTh = dto.LecturerNameTh.Trim();
        entity.LecturerNameEn = NullIfWhiteSpace(dto.LecturerNameEn);
        entity.Position = NullIfWhiteSpace(dto.Position);
        entity.AcademicRank = NullIfWhiteSpace(dto.AcademicRank);
        entity.Email = NullIfWhiteSpace(dto.Email);
        entity.Phone = NullIfWhiteSpace(dto.Phone);
        entity.Status = dto.Status.Trim();
        return entity;
    }

    private static void ValidateAggregate(SaveLecturerAggregateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.LecturerNameTh)) throw new ArgumentException("LecturerNameTh is required.");
        if (string.IsNullOrWhiteSpace(dto.Status)) throw new ArgumentException("Status is required.");
        foreach (var item in dto.Qualifications)
            if (string.IsNullOrWhiteSpace(item.DegreeLevel) || string.IsNullOrWhiteSpace(item.DegreeNameTh) || item.GraduationYear <= 0)
                throw new ArgumentException("Each qualification requires degree level, degree name, and graduation year.");
        foreach (var item in dto.MajorRoles)
        {
            if (item.MajorId <= 0 || string.IsNullOrWhiteSpace(item.RoleType) || item.StartDate == default)
                throw new ArgumentException("Each major role requires major, role type, and start date.");
        }
    }

    private async Task ValidateMajorRolesAsync(IReadOnlyCollection<SaveLecturerMajorRoleDto> roles, CancellationToken cancellationToken)
    {
        if (roles.GroupBy(x => new { x.MajorId, RoleType = x.RoleType.Trim() }).Any(x => x.Count() > 1))
            throw new InvalidOperationException("A lecturer cannot have the same role in the same major more than once.");
        var ids = roles.Select(x => x.MajorId).Distinct().ToArray();
        if (ids.Length > 0 && await _db.Majors.CountAsync(x => ids.Contains(x.MajorId), cancellationToken) != ids.Length)
            throw new ArgumentException("One or more selected majors do not exist.");
    }

    private async Task ReplaceChildrenAsync(Lecturer lecturer, SaveLecturerAggregateDto dto, CancellationToken cancellationToken)
    {
        _db.LecturerQualifications.AddRange(dto.Qualifications.Select(x => new LecturerQualification {
            LecturerId = lecturer.LecturerId, DegreeLevel = x.DegreeLevel.Trim(), DegreeNameTh = x.DegreeNameTh.Trim(),
            DegreeNameEn = NullIfWhiteSpace(x.DegreeNameEn), MajorFieldTh = NullIfWhiteSpace(x.MajorFieldTh),
            MajorFieldEn = NullIfWhiteSpace(x.MajorFieldEn), UniversityNameTh = NullIfWhiteSpace(x.UniversityNameTh),
            UniversityNameEn = NullIfWhiteSpace(x.UniversityNameEn), GraduationYear = x.GraduationYear, Remark = NullIfWhiteSpace(x.Remark)
        }));
        var ids = dto.MajorRoles.Select(x => x.MajorId).Distinct().ToArray();
        var nextSort = ids.Length == 0 ? new Dictionary<int, int>() : await _db.LecturerMajorRoles.Where(x => ids.Contains(x.MajorId))
            .GroupBy(x => x.MajorId).ToDictionaryAsync(x => x.Key, x => x.Max(y => y.SortOrder), cancellationToken);
        foreach (var item in dto.MajorRoles)
        {
            var order = nextSort.TryGetValue(item.MajorId, out var current) ? current + 1 : 1;
            nextSort[item.MajorId] = order;
            _db.LecturerMajorRoles.Add(new LecturerMajorRole {
                LecturerId = lecturer.LecturerId, MajorId = item.MajorId, RoleType = item.RoleType.Trim(), StartDate = item.StartDate,
                Remark = NullIfWhiteSpace(item.Remark), SortOrder = order
            });
        }
    }

    private static LecturerDetailDto ToDetailDto(Lecturer lecturer) => new()
    {
        LecturerId = lecturer.LecturerId, PrefixTh = lecturer.PrefixTh, LecturerNameTh = lecturer.LecturerNameTh, LecturerNameEn = lecturer.LecturerNameEn,
        Position = lecturer.Position, AcademicRank = lecturer.AcademicRank, Email = lecturer.Email, Phone = lecturer.Phone, Status = lecturer.Status,
        ImagePath = lecturer.ImagePath,
        Qualifications = lecturer.Qualifications.OrderByDescending(x => x.GraduationYear).Select(x => new LecturerQualificationDto {
            QualificationId = x.QualificationId, LecturerId = x.LecturerId, LecturerNameTh = lecturer.LecturerNameTh, LecturerNameEn = lecturer.LecturerNameEn,
            DegreeLevel = x.DegreeLevel, DegreeNameTh = x.DegreeNameTh, DegreeNameEn = x.DegreeNameEn, MajorFieldTh = x.MajorFieldTh,
            MajorFieldEn = x.MajorFieldEn, UniversityNameTh = x.UniversityNameTh, UniversityNameEn = x.UniversityNameEn, GraduationYear = x.GraduationYear, Remark = x.Remark
        }).ToList(),
        MajorRoles = lecturer.LecturerMajorRoles.OrderBy(x => x.SortOrder).Select(x => new LecturerMajorRoleDto {
            LecturerMajorRoleId = x.LecturerMajorRoleId, LecturerId = x.LecturerId, LecturerNameTh = lecturer.LecturerNameTh, LecturerNameEn = lecturer.LecturerNameEn,
            PrefixTh = lecturer.PrefixTh, AcademicRank = lecturer.AcademicRank, LecturerImagePath = lecturer.ImagePath, LecturerStatus = lecturer.Status,
            MajorId = x.MajorId, MajorNameTh = x.Major.MajorNameTh, MajorNameEn = x.Major.MajorNameEn, CurriculumId = x.Major.CurriculumId,
            CurriculumCode = x.Major.Curriculum.CurriculumCode, CurriculumNameTh = x.Major.Curriculum.CurriculumNameTh, RoleType = x.RoleType,
            StartDate = x.StartDate, Remark = x.Remark, SortOrder = x.SortOrder
        }).ToList()
    };
}
