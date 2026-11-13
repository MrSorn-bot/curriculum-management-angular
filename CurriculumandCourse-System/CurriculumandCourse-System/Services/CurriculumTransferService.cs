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
    private readonly IGenericRepository<CurriculumTransferCourse> _coursePairs;
    private readonly IGenericRepository<Course> _courses;
    private readonly IFileUpload _fileUpload;

    public CurriculumTransferService(
        IGenericRepository<CurriculumTransfer> repository,
        IGenericRepository<Curriculum> curriculums,
        IGenericRepository<CurriculumTransferCourse> coursePairs,
        IGenericRepository<Course> courses,
        IFileUpload fileUpload)
    {
        _repository = repository;
        _curriculums = curriculums;
        _coursePairs = coursePairs;
        _courses = courses;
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

        var curriculumChanged = entity.OldCurriculumId != dto.OldCurriculumId ||
                                entity.NewCurriculumId != dto.NewCurriculumId;
        if (curriculumChanged && await _coursePairs.FirstOrDefaultAsync(
                new CurriculumTransferHasCoursesSpecification(id),
                cancellationToken) is not null)
        {
            throw new InvalidOperationException("รายการนี้มีการจับคู่รายวิชาแล้ว กรุณาลบคู่รายวิชาก่อนเปลี่ยนหลักสูตร");
        }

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

    public async Task<IReadOnlyList<CurriculumTransferCourseDto>?> GetCoursePairsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        if (await _repository.GetByIdAsync(id, cancellationToken) is null)
            return null;

        return await _coursePairs.ListAsync<CurriculumTransferCourseDto>(
            new CurriculumTransferCoursesSpecification(id),
            cancellationToken);
    }

    public async Task<CurriculumTransferCourseOptionsDto?> GetCourseOptionsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        return new CurriculumTransferCourseOptionsDto
        {
            OldCourses = await _courses.ListAsync<CurriculumCourseOptionDto>(
                new CurriculumCourseOptionsSpecification(entity.OldCurriculumId),
                cancellationToken),
            NewCourses = await _courses.ListAsync<CurriculumCourseOptionDto>(
                new CurriculumCourseOptionsSpecification(entity.NewCurriculumId),
                cancellationToken)
        };
    }

    public async Task<IReadOnlyList<CurriculumTransferCourseDto>?> AddCoursePairAsync(
        int id,
        CreateCurriculumTransferCourseDto dto,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        if (await _courses.FirstOrDefaultAsync(
                new CourseInCurriculumSpecification(dto.OldCourseId, entity.OldCurriculumId),
                cancellationToken) is null)
            throw new ArgumentException("รายวิชาเดิมที่เลือกไม่อยู่ในหลักสูตรเก่า");

        if (await _courses.FirstOrDefaultAsync(
                new CourseInCurriculumSpecification(dto.NewCourseId, entity.NewCurriculumId),
                cancellationToken) is null)
            throw new ArgumentException("รายวิชาที่เลือกไม่อยู่ในหลักสูตรใหม่");

        if (await _coursePairs.FirstOrDefaultAsync(
                new CurriculumTransferCourseDuplicateSpecification(id, dto.OldCourseId, dto.NewCourseId),
                cancellationToken) is not null)
            throw new InvalidOperationException("คู่รายวิชานี้ถูกจับคู่ไว้แล้ว");

        await _coursePairs.AddAsync(new CurriculumTransferCourse
        {
            CurriculumTransferId = id,
            OldCourseId = dto.OldCourseId,
            NewCourseId = dto.NewCourseId,
            Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim()
        }, cancellationToken);
        await _coursePairs.SaveChangesAsync(cancellationToken);

        return await GetCoursePairsAsync(id, cancellationToken);
    }

    /// <summary>Adds many pairs at once (used by auto-matching). Pairs that already exist are skipped.</summary>
    public async Task<IReadOnlyList<CurriculumTransferCourseDto>?> AddCoursePairsAsync(
        int id,
        IReadOnlyCollection<CreateCurriculumTransferCourseDto> dtos,
        CancellationToken cancellationToken = default)
    {
        var entity = await _repository.GetByIdAsync(id, cancellationToken);
        if (entity is null)
            return null;

        if (dtos.Count == 0)
            throw new ArgumentException("ไม่มีคู่รายวิชาที่จะเพิ่ม");

        var oldCourseIds = (await _courses.ListAsync<CurriculumCourseOptionDto>(
                new CurriculumCourseOptionsSpecification(entity.OldCurriculumId), cancellationToken))
            .Select(x => x.CourseId).ToHashSet();
        var newCourseIds = (await _courses.ListAsync<CurriculumCourseOptionDto>(
                new CurriculumCourseOptionsSpecification(entity.NewCurriculumId), cancellationToken))
            .Select(x => x.CourseId).ToHashSet();

        if (dtos.Any(x => !oldCourseIds.Contains(x.OldCourseId) || !newCourseIds.Contains(x.NewCourseId)))
            throw new ArgumentException("มีรายวิชาที่ไม่อยู่ในหลักสูตรเก่าหรือหลักสูตรใหม่");

        var existing = (await GetCoursePairsAsync(id, cancellationToken))!
            .Select(x => (x.OldCourseId, x.NewCourseId))
            .ToHashSet();

        foreach (var dto in dtos)
        {
            if (!existing.Add((dto.OldCourseId, dto.NewCourseId)))
                continue;

            await _coursePairs.AddAsync(new CurriculumTransferCourse
            {
                CurriculumTransferId = id,
                OldCourseId = dto.OldCourseId,
                NewCourseId = dto.NewCourseId,
                Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim()
            }, cancellationToken);
        }

        await _coursePairs.SaveChangesAsync(cancellationToken);
        return await GetCoursePairsAsync(id, cancellationToken);
    }

    public async Task<bool> DeleteCoursePairAsync(
        int id,
        int pairId,
        CancellationToken cancellationToken = default)
    {
        var pair = await _coursePairs.FirstOrDefaultAsync(
            new CurriculumTransferCourseByIdSpecification(id, pairId),
            cancellationToken);
        if (pair is null)
            return false;

        _coursePairs.Delete(pair);
        await _coursePairs.SaveChangesAsync(cancellationToken);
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
