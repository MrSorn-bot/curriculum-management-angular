using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.CurriculumTransfer;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.CurriculumTransfer;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Services;

public sealed class CurriculumTransferService : ICurriculumTransferService
{
    private const string ComparisonFolder = "uploads/curriculum-comparisons";

    private readonly IGenericRepository<CurriculumTransfer> _repository;
    private readonly IGenericRepository<Curriculum> _curriculums;
    private readonly IFileUpload _fileUpload;

    public CurriculumTransferService(
        IGenericRepository<CurriculumTransfer> repository,
        IGenericRepository<Curriculum> curriculums,
        IFileUpload fileUpload)
    {
        _repository = repository;
        _curriculums = curriculums;
        _fileUpload = fileUpload;
    }

    public async Task<PagedResult<CurriculumTransferDto>> GetAllAsync(
        CurriculumTransferQueryParams query,
        CancellationToken cancellationToken = default)
    {
        Normalize(query);
        var spec = new CurriculumTransferListSpecification(query);

        return new PagedResult<CurriculumTransferDto>
        {
            PageIndex = Math.Max(1, query.PageIndex),
            PageSize = Math.Max(1, query.PageSize),
            TotalCount = await _repository.CountAsync(spec, cancellationToken),
            Data = await _repository.ListAsync<CurriculumTransferDto>(spec, cancellationToken)
        };
    }

    public Task<CurriculumTransferDto?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default) =>
        _repository.FirstOrDefaultAsync<CurriculumTransferDto>(
            new CurriculumTransferByIdSpecification(id),
            cancellationToken);

    public async Task<CurriculumTransferDto> CreateAsync(
        CreateCurriculumTransferDto dto,
        CancellationToken cancellationToken = default)
    {
        await ValidateAsync(
            dto.OldCurriculumId,
            dto.NewCurriculumId,
            null,
            cancellationToken);

        var entity = new CurriculumTransfer
        {
            OldCurriculumId = dto.OldCurriculumId,
            NewCurriculumId = dto.NewCurriculumId,
            Status = NormalizeStatus(dto.Status)
        };

        await _repository.AddAsync(entity, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(entity.CurriculumTransferId, cancellationToken))!;
    }

    public async Task<CurriculumTransferDto?> UpdateAsync(
        int id,
        UpdateCurriculumTransferDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        await ValidateAsync(
            dto.OldCurriculumId,
            dto.NewCurriculumId,
            id,
            cancellationToken);

        entity.OldCurriculumId = dto.OldCurriculumId;
        entity.NewCurriculumId = dto.NewCurriculumId;
        entity.Status = NormalizeStatus(dto.Status);

        _repository.Update(entity);
        await _repository.SaveChangesAsync(cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<CurriculumTransferDto?> AddFilesAsync(
        int id,
        IReadOnlyCollection<IFormFile> files,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        DocumentFileHelper.ValidatePdfFiles(files);
        var uploadedPaths = new List<string>();

        try
        {
            foreach (var file in files)
            {
                uploadedPaths.Add(await _fileUpload.UploadFileAsync(
                    file,
                    ComparisonFolder,
                    cancellationToken));
            }

            entity.ComparisonFilePaths = DocumentFileHelper.Join(
                DocumentFileHelper.Split(entity.ComparisonFilePaths).Concat(uploadedPaths));

            _repository.Update(entity);
            await _repository.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            DeletePhysicalFiles(uploadedPaths);
            throw;
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<CurriculumTransferDto?> DeleteFileAsync(
        int id,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        var current = DocumentFileHelper.Split(entity.ComparisonFilePaths);
        var target = current.FirstOrDefault(path =>
            string.Equals(path, filePath, StringComparison.OrdinalIgnoreCase));

        if (target is null)
            throw new ArgumentException("ไม่พบไฟล์นี้ในรายการเอกสารการเทียบหลักสูตร");

        entity.ComparisonFilePaths = DocumentFileHelper.Join(current.Where(path =>
            !string.Equals(path, target, StringComparison.OrdinalIgnoreCase)));

        _repository.Update(entity);
        await _repository.SaveChangesAsync(cancellationToken);
        TryDeletePhysicalFile(target);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return false;

        var filesToDelete = DocumentFileHelper.Split(entity.ComparisonFilePaths);
        _repository.Delete(entity);
        await _repository.SaveChangesAsync(cancellationToken);
        DeletePhysicalFiles(filesToDelete);
        return true;
    }

    private async Task ValidateAsync(
        int oldId,
        int newId,
        int? excludeId,
        CancellationToken cancellationToken)
    {
        if (oldId <= 0 || newId <= 0 || oldId == newId)
            throw new ArgumentException("หลักสูตรเก่าและหลักสูตรใหม่ต้องเป็นคนละหลักสูตร");

        var oldCurriculum = await _curriculums.GetByIdAsync(oldId, cancellationToken);
        var newCurriculum = await _curriculums.GetByIdAsync(newId, cancellationToken);
        if (oldCurriculum is null || newCurriculum is null)
            throw new ArgumentException("ไม่พบหลักสูตรเก่าหรือหลักสูตรใหม่ที่เลือก");

        if (await _repository.FirstOrDefaultAsync(
                new CurriculumTransferDuplicateSpecification(oldId, newId, excludeId),
                cancellationToken) is not null)
        {
            throw new InvalidOperationException("มีรายการเอกสารการเทียบสำหรับคู่หลักสูตรนี้อยู่แล้ว");
        }
    }

    private static void Normalize(CurriculumTransferQueryParams query)
    {
        query.Search = query.Search?.Trim();
        query.Status = string.IsNullOrWhiteSpace(query.Status)
            ? null
            : NormalizeStatus(query.Status);
    }

    private static string NormalizeStatus(string? value)
    {
        var result = string.IsNullOrWhiteSpace(value)
            ? "ACTIVE"
            : value.Trim().ToUpperInvariant();

        return result is "ACTIVE" or "INACTIVE"
            ? result
            : throw new ArgumentException("Status must be ACTIVE or INACTIVE.");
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
}
