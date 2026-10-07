using Core.Interfaces;
using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Major;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.Major;
using CurriculumManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class MajorService : IMajorService
{
    private const string CareerFolder = "uploads/majors/career";
    private const string Tqf2Folder = "uploads/majors/tqf2";

    private readonly IGenericRepository<Major> _majorRepository;
    private readonly IGenericRepository<Curriculum> _curriculumRepository;
    private readonly IGenericRepository<MajorMaster> _majorMasterRepository;
    private readonly ApplicationDbContext _db;
    private readonly IFileUpload _fileUpload;

    public MajorService(
        IGenericRepository<Major> majorRepository,
        IGenericRepository<Curriculum> curriculumRepository,
        IGenericRepository<MajorMaster> majorMasterRepository,
        ApplicationDbContext db,
        IFileUpload fileUpload)
    {
        _majorRepository = majorRepository;
        _curriculumRepository = curriculumRepository;
        _majorMasterRepository = majorMasterRepository;
        _db = db;
        _fileUpload = fileUpload;
    }

    public async Task<PagedResult<MajorDto>> GetAllAsync(
        MajorQueryParams query,
        CancellationToken cancellationToken = default)
    {
        NormalizeQuery(query);

        var spec = new MajorListSpecification(query);
        var data = await _majorRepository.ListAsync<MajorDto>(spec, cancellationToken);
        var totalCount = await _majorRepository.CountAsync(spec, cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<MajorDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public Task<MajorDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var spec = new MajorByIdSpecification(id);
        return _majorRepository.FirstOrDefaultAsync<MajorDto>(spec, cancellationToken);
    }

    public async Task<MajorDto> CreateAsync(
        CreateMajorDto dto,
        CancellationToken cancellationToken = default)
    {
        ValidateDto(dto.CurriculumId, dto.MajorMasterId, dto.MajorCode, dto.MinTotalCredits);
        await EnsureCurriculumExistsAsync(dto.CurriculumId, cancellationToken);
        var majorMaster = await GetMajorMasterAsync(dto.MajorMasterId, cancellationToken);
        await EnsureMajorCodeAvailableAsync(dto.CurriculumId, dto.MajorCode, null, cancellationToken);

        var entity = new Major
        {
            CurriculumId = dto.CurriculumId,
            MajorMasterId = dto.MajorMasterId,
            MajorCode = dto.MajorCode.Trim().ToUpperInvariant(),
            MajorNameTh = majorMaster.NameTh,
            MajorNameEn = majorMaster.NameEn,
            Description = dto.Description?.Trim(),
            MinTotalCredits = dto.MinTotalCredits,
            Status = NormalizeStatus(dto.Status),
            SortOrder = await SortOrderManager.NextAsync(
                _db.Majors.Where(x => x.CurriculumId == dto.CurriculumId),
                x => x.SortOrder,
                cancellationToken)
        };

        await _majorRepository.AddAsync(entity, cancellationToken);
        await _majorRepository.SaveChangesAsync(cancellationToken);

        return (await GetByIdAsync(entity.MajorId, cancellationToken))!;
    }

    public async Task<MajorDto?> UpdateAsync(
        int id,
        UpdateMajorDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _majorRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        ValidateDto(dto.CurriculumId, dto.MajorMasterId, dto.MajorCode, dto.MinTotalCredits);
        await EnsureCurriculumExistsAsync(dto.CurriculumId, cancellationToken);
        var majorMaster = await GetMajorMasterAsync(dto.MajorMasterId, cancellationToken);
        await EnsureMajorCodeAvailableAsync(dto.CurriculumId, dto.MajorCode, id, cancellationToken);

        entity.CurriculumId = dto.CurriculumId;
        entity.MajorMasterId = dto.MajorMasterId;
        entity.MajorCode = dto.MajorCode.Trim().ToUpperInvariant();
        entity.MajorNameTh = majorMaster.NameTh;
        entity.MajorNameEn = majorMaster.NameEn;
        entity.Description = dto.Description?.Trim();
        entity.MinTotalCredits = dto.MinTotalCredits;
        entity.Status = NormalizeStatus(dto.Status);

        _majorRepository.Update(entity);
        await _majorRepository.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public Task<MajorDto?> AddCareerFilesAsync(
        int id,
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken = default) =>
        AddDocumentFilesAsync(id, files, CareerFolder, isCareer: true, cancellationToken);

    public Task<MajorDto?> AddTqf2FilesAsync(
        int id,
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken = default) =>
        AddDocumentFilesAsync(id, files, Tqf2Folder, isCareer: false, cancellationToken);

    public Task<MajorDto?> DeleteCareerFileAsync(
        int id,
        string filePath,
        CancellationToken cancellationToken = default) =>
        DeleteDocumentFileAsync(id, filePath, isCareer: true, cancellationToken);

    public Task<MajorDto?> DeleteTqf2FileAsync(
        int id,
        string filePath,
        CancellationToken cancellationToken = default) =>
        DeleteDocumentFileAsync(id, filePath, isCareer: false, cancellationToken);

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _majorRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return false;

        var filesToDelete = DocumentFileHelper.Split(entity.CareerFilePaths)
            .Concat(DocumentFileHelper.Split(entity.Tqf2FilePaths))
            .ToArray();

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var scope = _db.Majors.Where(x => x.CurriculumId == entity.CurriculumId);
        _majorRepository.Delete(entity);
        await _majorRepository.SaveChangesAsync(cancellationToken);
        await SortOrderManager.NormalizeAfterDeleteAsync(
            _db,
            scope,
            x => x.SortOrder,
            (x, value) => x.SortOrder = value,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        DeletePhysicalFiles(filesToDelete);
        return true;
    }

    public async Task ReorderAsync(
        int id,
        ReorderRequest request,
        CancellationToken cancellationToken = default)
    {
        var entity = await _db.Majors.SingleOrDefaultAsync(
            x => x.MajorId == id,
            cancellationToken) ?? throw new KeyNotFoundException();

        await SortOrderManager.ReorderAsync(
            _db,
            _db.Majors.Where(x => x.CurriculumId == entity.CurriculumId),
            entity,
            x => x.SortOrder,
            (x, value) => x.SortOrder = value,
            request.NewOrder,
            cancellationToken);
    }

    private async Task<MajorDto?> AddDocumentFilesAsync(
        int id,
        IReadOnlyCollection<IFormFile> files,
        string folder,
        bool isCareer,
        CancellationToken cancellationToken)
    {
        var entity = await _majorRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        DocumentFileHelper.ValidatePdfFiles(files);
        var uploadedPaths = new List<string>();

        try
        {
            foreach (var file in files)
                uploadedPaths.Add(await _fileUpload.UploadFileAsync(file, folder, cancellationToken));

            var existing = DocumentFileHelper.Split(
                isCareer ? entity.CareerFilePaths : entity.Tqf2FilePaths);
            var combined = DocumentFileHelper.Join(existing.Concat(uploadedPaths));

            if (isCareer)
                entity.CareerFilePaths = combined;
            else
                entity.Tqf2FilePaths = combined;

            _majorRepository.Update(entity);
            await _majorRepository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            DeletePhysicalFiles(uploadedPaths);
            throw;
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task<MajorDto?> DeleteDocumentFileAsync(
        int id,
        string filePath,
        bool isCareer,
        CancellationToken cancellationToken)
    {
        var entity = await _majorRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        var current = DocumentFileHelper.Split(
            isCareer ? entity.CareerFilePaths : entity.Tqf2FilePaths);

        var target = current.FirstOrDefault(path =>
            string.Equals(path, filePath, StringComparison.OrdinalIgnoreCase));
        if (target is null)
            throw new ArgumentException("ไม่พบไฟล์นี้ในรายการเอกสารของสาขา");

        var updated = DocumentFileHelper.Join(current.Where(path =>
            !string.Equals(path, target, StringComparison.OrdinalIgnoreCase)));

        if (isCareer)
            entity.CareerFilePaths = updated;
        else
            entity.Tqf2FilePaths = updated;

        _majorRepository.Update(entity);
        await _majorRepository.SaveChangesAsync(cancellationToken);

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

    private async Task EnsureCurriculumExistsAsync(
        int curriculumId,
        CancellationToken cancellationToken)
    {
        if (curriculumId <= 0)
            throw new ArgumentException("CurriculumId must be greater than 0.");

        var curriculum = await _curriculumRepository.GetByIdAsync(curriculumId, cancellationToken);
        if (curriculum is null)
            throw new ArgumentException($"CurriculumId '{curriculumId}' does not exist.");
    }

    private static void ValidateDto(
        int curriculumId,
        int majorMasterId,
        string? majorCode,
        int minTotalCredits)
    {
        if (curriculumId <= 0)
            throw new ArgumentException("CurriculumId must be greater than 0.");

        if (majorMasterId <= 0)
            throw new ArgumentException("MajorMasterId must be greater than 0.");

        if (string.IsNullOrWhiteSpace(majorCode) || majorCode.Trim().Length > 30)
            throw new ArgumentException("MajorCode is required and must be at most 30 characters.");

        if (minTotalCredits < 0)
            throw new ArgumentException("MinTotalCredits cannot be negative.");
    }

    private async Task EnsureMajorCodeAvailableAsync(
        int curriculumId,
        string majorCode,
        int? excludedMajorId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = majorCode.Trim().ToUpperInvariant();
        if (await _db.Majors.AnyAsync(
                x => x.CurriculumId == curriculumId &&
                     x.MajorId != excludedMajorId &&
                     x.MajorCode == normalizedCode,
                cancellationToken))
            throw new InvalidOperationException("MajorCode already exists in this curriculum.");
    }

    private async Task<MajorMaster> GetMajorMasterAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var entity = await _majorMasterRepository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            throw new ArgumentException($"MajorMasterId '{id}' does not exist.");
        return entity;
    }

    private static string NormalizeStatus(string? status)
    {
        var value = string.IsNullOrWhiteSpace(status)
            ? "ACTIVE"
            : status.Trim().ToUpperInvariant();

        if (value is not ("ACTIVE" or "INACTIVE"))
            throw new ArgumentException("Status must be ACTIVE or INACTIVE.");

        return value;
    }

    private static void NormalizeQuery(MajorQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Status))
            query.Status = NormalizeStatus(query.Status);

        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();
    }
}
