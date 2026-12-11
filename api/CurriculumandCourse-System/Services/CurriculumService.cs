using Core.Interfaces;
using CurriculumandCourse_System.Data;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;
using CurriculumandCourse_System.Models.DTOs.Curriculum;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.Curriculum;
using CurriculumandCourse_System.Models.DTOs.Common;

namespace CurriculumandCourse_System.Services;

public sealed class CurriculumService : ICurriculumService
{
    private const string Tqf2Folder = "uploads/curriculums/tqf2";

    private readonly IGenericRepository<CurriculumManagement.Models.Curriculum> _repository;
    private readonly IFileUpload _fileUpload;
    private readonly ApplicationDbContext _db;

    public CurriculumService(
        IGenericRepository<CurriculumManagement.Models.Curriculum> repository,
        IFileUpload fileUpload,
        ApplicationDbContext db)
    {
        _repository = repository;
        _fileUpload = fileUpload;
        _db = db;
    }

    public async Task<PagedResult<CurriculumDto>> GetAllAsync(
        CurriculumQueryParams query,
        CancellationToken cancellationToken = default)
    {
        var spec = new CurriculumListSpecification(query);
        var data = await _repository.ListAsync<CurriculumDto>(spec, cancellationToken);
        var totalCount = await _repository.CountAsync(spec, cancellationToken);


        return Paging.Create(query, totalCount, data);
    }

    public Task<CurriculumDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new CurriculumByIdSpecification(id);
        return _repository.FirstOrDefaultAsync<CurriculumDto>(spec, cancellationToken);
    }

    public async Task<CurriculumDto> CreateAsync(
        CreateCurriculumDto dto,
        CancellationToken cancellationToken = default)
    {
        await EnsureNotDuplicateAsync(dto.CurriculumCode, dto.CurriculumYear, null, cancellationToken);

        var entity = new CurriculumManagement.Models.Curriculum
        {
            CurriculumCode = dto.CurriculumCode.Trim(),
            CurriculumNameTh = dto.CurriculumNameTh.Trim(),
            CurriculumNameEn = dto.CurriculumNameEn?.Trim(),
            CurriculumYear = dto.CurriculumYear,
            CurriculumType = NormalizeCurriculumType(dto.CurriculumType),
            StartAcademicYear = dto.StartAcademicYear,
            CouncilApprovalDate = dto.CouncilApprovalDate,
            DegreeLevel = NormalizeDegreeLevel(dto.DegreeLevel),
            DegreeNameTh = dto.DegreeNameTh?.Trim(),
            DegreeNameEn = dto.DegreeNameEn?.Trim(),
            DegreeAbbrTh = dto.DegreeAbbrTh?.Trim(),
            DegreeAbbrEn = dto.DegreeAbbrEn?.Trim(),
            Status = NormalizeStatus(dto.Status),
            Description = dto.Description?.Trim()
        };

        await _repository.AddAsync(entity, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.CurriculumId, cancellationToken))!;
    }

    public async Task<CurriculumDto?> UpdateAsync(
        int id,
        UpdateCurriculumDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        await EnsureNotDuplicateAsync(dto.CurriculumCode, dto.CurriculumYear, id, cancellationToken);

        entity.CurriculumCode = dto.CurriculumCode.Trim();
        entity.CurriculumNameTh = dto.CurriculumNameTh.Trim();
        entity.CurriculumNameEn = dto.CurriculumNameEn?.Trim();
        entity.CurriculumYear = dto.CurriculumYear;
        if (dto.CurriculumType is not null)
            entity.CurriculumType = NormalizeCurriculumType(dto.CurriculumType);
        entity.StartAcademicYear = dto.StartAcademicYear;
        entity.CouncilApprovalDate = dto.CouncilApprovalDate;
        entity.DegreeLevel = NormalizeDegreeLevel(dto.DegreeLevel);
        entity.DegreeNameTh = dto.DegreeNameTh?.Trim();
        entity.DegreeNameEn = dto.DegreeNameEn?.Trim();
        entity.DegreeAbbrTh = dto.DegreeAbbrTh?.Trim();
        entity.DegreeAbbrEn = dto.DegreeAbbrEn?.Trim();
        entity.Status = NormalizeStatus(dto.Status);
        entity.Description = dto.Description?.Trim();

        _repository.Update(entity);
        await _repository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return false;

        if (await _db.Majors.AnyAsync(x => x.CurriculumId == id, cancellationToken))
            throw new BusinessRuleException("ไม่สามารถลบหลักสูตรนี้ได้ เพราะยังมีสาขาวิชาอยู่ในหลักสูตร");

        if (await _db.CurriculumTransfers.AnyAsync(
                x => x.OldCurriculumId == id || x.NewCurriculumId == id, cancellationToken))
            throw new BusinessRuleException("ไม่สามารถลบหลักสูตรนี้ได้ เพราะมีการเทียบโอนระหว่างหลักสูตรที่ใช้หลักสูตรนี้อยู่");

        var filesToDelete = DocumentFileHelper.Split(entity.Tqf2FilePaths);
        _repository.Delete(entity);
        await _repository.SaveChangesAsync(cancellationToken);
        DeletePhysicalFiles(filesToDelete);
        return true;
    }

    /// <summary>มคอ.2 is a single book per curriculum: a new upload replaces the current file.</summary>
    public async Task<CurriculumDto?> SetTqf2FileAsync(
        int id,
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        DocumentFileHelper.ValidatePdfFiles([file]);
        var previousFiles = DocumentFileHelper.Split(entity.Tqf2FilePaths);
        var uploadedPath = await _fileUpload.UploadFileAsync(file, Tqf2Folder, cancellationToken);

        try
        {
            entity.Tqf2FilePaths = uploadedPath;
            _repository.Update(entity);
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            TryDeletePhysicalFile(uploadedPath);
            throw;
        }

        DeletePhysicalFiles(previousFiles);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<CurriculumDto?> DeleteTqf2FileAsync(
        int id,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        var current = DocumentFileHelper.Split(entity.Tqf2FilePaths);
        var target = current.FirstOrDefault(path =>
            string.Equals(path, filePath, StringComparison.OrdinalIgnoreCase));
        if (target is null)
            throw new ArgumentException("ไม่พบไฟล์นี้ในรายการเอกสาร มคอ.2 ของหลักสูตร");

        entity.Tqf2FilePaths = DocumentFileHelper.Join(current.Where(path =>
            !string.Equals(path, target, StringComparison.OrdinalIgnoreCase)));

        _repository.Update(entity);
        await _repository.SaveChangesAsync(cancellationToken);

        TryDeletePhysicalFile(target);
        return await GetByIdAsync(id, cancellationToken);
    }

    private void DeletePhysicalFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths)
            TryDeletePhysicalFile(path);
    }

    private void TryDeletePhysicalFile(string path)
    {
        try
        {
            _fileUpload.DeleteFile(path);
        }
        catch (IOException)
        {
            // DB data is already correct; stale files can be cleaned up later.
        }
        catch (UnauthorizedAccessException)
        {
            // DB data is already correct; stale files can be cleaned up later.
        }
    }

    private async Task EnsureNotDuplicateAsync(
        string code,
        short year,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        var spec = new CurriculumDuplicateSpecification(code.Trim(), year, excludeId);
        var duplicate = await _repository.FirstOrDefaultAsync(spec, cancellationToken);

        if (duplicate is not null)
            throw new BusinessRuleException(
                $"รหัสหลักสูตร '{code}' ปี {year} มีอยู่แล้ว");
    }

    private static string NormalizeDegreeLevel(string? degreeLevel)
    {
        var value = string.IsNullOrWhiteSpace(degreeLevel)
            ? "BACHELOR"
            : degreeLevel.Trim().ToUpperInvariant();

        if (value is not ("BACHELOR" or "MASTER" or "DOCTORATE"))
            throw new ArgumentException("ระดับปริญญาต้องเป็น BACHELOR, MASTER หรือ DOCTORATE");

        return value;
    }

    private static string NormalizeCurriculumType(string? curriculumType)
    {
        var value = string.IsNullOrWhiteSpace(curriculumType)
            ? "NEW"
            : curriculumType.Trim().ToUpperInvariant();

        if (value is not ("NEW" or "REVISED"))
            throw new ArgumentException("ประเภทหลักสูตรต้องเป็น NEW หรือ REVISED");

        return value;
    }

    private static string NormalizeStatus(string? status)
    {
        var value = string.IsNullOrWhiteSpace(status)
            ? "ACTIVE"
            : status.Trim().ToUpperInvariant();

        if (value is not ("ACTIVE" or "INACTIVE"))
            throw new ArgumentException("สถานะต้องเป็น ACTIVE หรือ INACTIVE");

        return value;
    }
}
