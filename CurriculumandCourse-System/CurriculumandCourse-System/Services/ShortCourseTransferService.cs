using Core.Interfaces;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.ShortCourseTransfer;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.ShortCourseTransfer;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Services;

public sealed class ShortCourseTransferService : IShortCourseTransferService
{
    private readonly IGenericRepository<ShortCourseTransfer> _repository;
    private readonly IGenericRepository<Course> _courses;

    public ShortCourseTransferService(IGenericRepository<ShortCourseTransfer> repository, IGenericRepository<Course> courses)
    {
        _repository = repository;
        _courses = courses;
    }

    public async Task<PagedResult<ShortCourseTransferDto>> GetAllAsync(ShortCourseTransferQueryParams q, CancellationToken ct = default)
    {
        Normalize(q);
        var searchedId = int.TryParse(q.Search, out var id) ? id : (int?)null;
        var specification = new ShortCourseTransferListSpecification(q, searchedId);
        return new()
        {
            PageIndex = Math.Max(1, q.PageIndex),
            PageSize = Math.Max(1, q.PageSize),
            TotalCount = await _repository.CountAsync(specification, ct),
            Data = await _repository.ListAsync<ShortCourseTransferDto>(specification, ct)
        };
    }

    public async Task<PagedResult<ShortCourseTransferSourceSummaryDto>> GetSourcesAsync(
        ShortCourseTransferSourceQueryParams q,
        CancellationToken ct = default)
    {
        Normalize(q);
        var searchedId = int.TryParse(q.Search, out var id) ? id : (int?)null;
        var sourceCourses = await _courses.ListAsync<ShortCourseTransferSourceSummaryDto>(
            new ShortCourseTransferSourcesSpecification(q, searchedId), ct);

        var sourceIds = sourceCourses.Select(x => x.SourceCourseId).ToArray();
        IReadOnlyList<ShortCourseTransferDto> transferRows = sourceIds.Length == 0
            ? Array.Empty<ShortCourseTransferDto>()
            : await _repository.ListAsync<ShortCourseTransferDto>(
                new ShortCourseTransferAggregateRowsSpecification(sourceIds), ct);
        var transfersBySource = transferRows.ToLookup(x => x.SourceCourseId);

        var summaries = sourceCourses.Select(source =>
        {
            var transfers = transfersBySource[source.SourceCourseId];
            return new ShortCourseTransferSourceSummaryDto
            {
                SourceCourseId = source.SourceCourseId,
                SourceCourseCode = source.SourceCourseCode,
                SourceCourseNameTh = source.SourceCourseNameTh,
                SourceCourseNameEn = source.SourceCourseNameEn,
                SourceCourseYear = source.SourceCourseYear,
                SourceCourseStatus = source.SourceCourseStatus,
                TransferCourseCount = transfers.Select(x => x.TargetCourseId).Distinct().Count(),
                TotalTransferCredits = transfers.Sum(x => x.TransferCredits),
                ActiveCount = transfers.Count(x => x.Status == "ACTIVE"),
                InactiveCount = transfers.Count(x => x.Status == "INACTIVE")
            };
        });

        var descending = string.Equals(q.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        IOrderedEnumerable<ShortCourseTransferSourceSummaryDto> ordered;
        switch (q.SortBy)
        {
            case "transferCourseCount":
                ordered = descending
                    ? summaries.OrderByDescending(x => x.TransferCourseCount).ThenBy(x => x.SourceCourseId)
                    : summaries.OrderBy(x => x.TransferCourseCount).ThenBy(x => x.SourceCourseId);
                break;
            case "totalTransferCredits":
                ordered = descending
                    ? summaries.OrderByDescending(x => x.TotalTransferCredits).ThenBy(x => x.SourceCourseId)
                    : summaries.OrderBy(x => x.TotalTransferCredits).ThenBy(x => x.SourceCourseId);
                break;
            case "sourceCourseId":
                ordered = descending
                    ? summaries.OrderByDescending(x => x.SourceCourseId)
                    : summaries.OrderBy(x => x.SourceCourseId);
                break;
            case "status":
                ordered = descending
                    ? summaries.OrderByDescending(x => x.SourceCourseStatus).ThenBy(x => x.SourceCourseId)
                    : summaries.OrderBy(x => x.SourceCourseStatus).ThenBy(x => x.SourceCourseId);
                break;
            case "sourceCourseNameTh":
            default:
                ordered = descending
                    ? summaries.OrderByDescending(x => x.SourceCourseNameTh).ThenBy(x => x.SourceCourseId)
                    : summaries.OrderBy(x => x.SourceCourseNameTh).ThenBy(x => x.SourceCourseId);
                break;
        }

        var page = Math.Max(1, q.PageIndex);
        var size = Math.Max(1, q.PageSize);
        var totalCount = ordered.Count();
        return new PagedResult<ShortCourseTransferSourceSummaryDto>
        {
            PageIndex = page,
            PageSize = size,
            TotalCount = totalCount,
            Data = ordered.Skip((page - 1) * size).Take(size).ToList()
        };
    }

    public Task<ShortCourseTransferDto?> GetByIdAsync(int id, CancellationToken ct = default)
        => _repository.FirstOrDefaultAsync<ShortCourseTransferDto>(new ShortCourseTransferByIdSpecification(id), ct);

    public async Task<ShortCourseTransferDto> CreateAsync(CreateShortCourseTransferDto dto, CancellationToken ct = default)
    {
        await ValidateAsync(dto.SourceCourseId, dto.TargetCourseId, dto.TransferCredits, null, ct);
        var entity = new ShortCourseTransfer
        {
            SourceCourseId = dto.SourceCourseId,
            TargetCourseId = dto.TargetCourseId,
            TransferCredits = dto.TransferCredits,
            Status = NormalizeStatus(dto.Status)
        };
        await _repository.AddAsync(entity, ct);
        await _repository.SaveChangesAsync(ct);
        return (await GetByIdAsync(entity.ShortCourseTransferId, ct))!;
    }

    public async Task<ShortCourseTransferDto?> UpdateAsync(int id, UpdateShortCourseTransferDto dto, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct);
        if (entity is null) return null;

        await ValidateAsync(dto.SourceCourseId, dto.TargetCourseId, dto.TransferCredits, id, ct);
        entity.SourceCourseId = dto.SourceCourseId;
        entity.TargetCourseId = dto.TargetCourseId;
        entity.TransferCredits = dto.TransferCredits;
        entity.Status = NormalizeStatus(dto.Status);
        _repository.Update(entity);
        await _repository.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await _repository.GetByIdAsync(id, ct);
        if (entity is null) return false;
        _repository.Delete(entity);
        await _repository.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<TargetCourseOptionDto>> GetTargetCourseOptionsAsync(TargetCourseOptionQueryParams q, CancellationToken ct = default)
    {
        q.Search = string.IsNullOrWhiteSpace(q.Search) ? null : q.Search.Trim();
        if (q.SourceCourseId.HasValue)
        {
            var source = await _courses.GetByIdAsync(q.SourceCourseId.Value, ct);
            if (source is null) throw new ArgumentException($"ไม่พบหลักสูตร/รายวิชาระยะสั้น ID {q.SourceCourseId.Value}");
            if (source.CourseType != 1) throw new ArgumentException("รายวิชาต้นทางไม่ใช่หลักสูตร/รายวิชาระยะสั้น");
        }

        var searchedId = int.TryParse(q.Search, out var id) ? id : (int?)null;
        var options = (await _courses.ListAsync<TargetCourseOptionDto>(
            new TargetCourseOptionsSpecification(q, searchedId), ct)).ToList();
        if (!q.SourceCourseId.HasValue) return options.Take(20).ToList();

        var existing = await _repository.ListAsync(new ShortCourseTransfersBySourceSpecification(q.SourceCourseId.Value), ct);
        var existingTargetIds = existing.Select(x => x.TargetCourseId).ToHashSet();
        foreach (var option in options) option.AlreadyAdded = existingTargetIds.Contains(option.CourseId);
        return q.OnlyNotAdded
            ? options.Where(x => !x.AlreadyAdded).Take(20).ToList()
            : options.Take(20).ToList();
    }

    public async Task<BulkCreateShortCourseTransferResultDto> CreateBulkAsync(BulkCreateShortCourseTransferDto dto, CancellationToken ct = default)
    {
        var result = new BulkCreateShortCourseTransferResultDto();
        var source = await _courses.GetByIdAsync(dto.SourceCourseId, ct);
        if (source is null) { result.Errors.Add($"ไม่พบหลักสูตร/รายวิชาระยะสั้น ID {dto.SourceCourseId}"); return result; }
        if (source.CourseType != 1) { result.Errors.Add("รายวิชาต้นทางไม่ใช่หลักสูตร/รายวิชาระยะสั้น"); return result; }

        var requestTargetIds = new HashSet<int>();
        foreach (var item in dto.Items)
        {
            if (!requestTargetIds.Add(item.TargetCourseId))
            {
                result.SkippedCount++;
                result.Messages.Add($"รายการรายวิชา ID {item.TargetCourseId} ซ้ำในคำขอ จึงข้ามรายการนี้");
                continue;
            }

            try
            {
                var target = await ValidateTargetAsync(dto.SourceCourseId, item.TargetCourseId, item.TransferCredits, ct);
                if (await _repository.FirstOrDefaultAsync(
                    new ShortCourseTransferDuplicateSpecification(dto.SourceCourseId, item.TargetCourseId), ct) is not null)
                {
                    result.SkippedCount++;
                    result.Messages.Add($"รายการ {CourseLabel(target)} มีอยู่แล้ว จึงข้ามรายการนี้");
                    continue;
                }

                await _repository.AddAsync(new ShortCourseTransfer
                {
                    SourceCourseId = dto.SourceCourseId,
                    TargetCourseId = item.TargetCourseId,
                    TransferCredits = item.TransferCredits,
                    Status = NormalizeStatus(item.Status)
                }, ct);
                result.CreatedCount++;
            }
            catch (ArgumentException ex)
            {
                result.Errors.Add(ex.Message);
            }
        }

        if (result.CreatedCount > 0)
        {
            await _repository.SaveChangesAsync(ct);
            result.Messages.Add($"เพิ่มรายวิชาที่เทียบได้สำเร็จ {result.CreatedCount} รายการ");
        }
        return result;
    }

    private async Task ValidateAsync(int sourceId, int targetId, int transferCredits, int? excludeId, CancellationToken ct)
    {
        var source = await _courses.GetByIdAsync(sourceId, ct);
        if (source is null) throw new ArgumentException($"ไม่พบหลักสูตร/รายวิชาระยะสั้น ID {sourceId}");
        if (source.CourseType != 1) throw new ArgumentException("รายวิชาต้นทางไม่ใช่หลักสูตร/รายวิชาระยะสั้น");
        await ValidateTargetAsync(sourceId, targetId, transferCredits, ct);
        if (await _repository.FirstOrDefaultAsync(new ShortCourseTransferDuplicateSpecification(sourceId, targetId, excludeId), ct) is not null)
            throw new InvalidOperationException("รายการเทียบโอนนี้มีอยู่แล้ว");
    }

    private async Task<Course> ValidateTargetAsync(int sourceId, int targetId, int transferCredits, CancellationToken ct)
    {
        if (sourceId == targetId) throw new ArgumentException("รายวิชาต้นทางและปลายทางต้องเป็นคนละรายวิชา");
        var target = await _courses.GetByIdAsync(targetId, ct);
        if (target is null) throw new ArgumentException($"ไม่พบรายวิชาปลายทาง ID {targetId}");
        if (target.CourseType != 0) throw new ArgumentException($"รายวิชาปลายทาง {CourseLabel(target)} ไม่ใช่รายวิชาปกติ");
        if (transferCredits <= 0) throw new ArgumentException($"หน่วยกิตที่เทียบได้ของ {CourseLabel(target)} ต้องมากกว่า 0");
        if (transferCredits > target.Credit) throw new ArgumentException($"หน่วยกิตที่เทียบได้ของ {CourseLabel(target)} ห้ามเกิน {target.Credit}");
        return target;
    }

    private static string CourseLabel(Course course) => string.IsNullOrWhiteSpace(course.CourseCode)
        ? $"#{course.CourseId} - {course.CourseNameTh}" : course.CourseCode;

    private static void Normalize(ShortCourseTransferQueryParams q)
    {
        q.Search = string.IsNullOrWhiteSpace(q.Search) ? null : q.Search.Trim();
        q.Status = string.IsNullOrWhiteSpace(q.Status) ? null : NormalizeStatus(q.Status);
        q.SortBy = string.IsNullOrWhiteSpace(q.SortBy) ? null : q.SortBy.Trim();
        q.SortDirection = string.Equals(q.SortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
    }

    private static void Normalize(ShortCourseTransferSourceQueryParams q)
    {
        q.Search = string.IsNullOrWhiteSpace(q.Search) ? null : q.Search.Trim();
        q.Status = string.IsNullOrWhiteSpace(q.Status) ? null : NormalizeStatus(q.Status);
        q.SortBy = string.IsNullOrWhiteSpace(q.SortBy) ? "sourceCourseNameTh" : q.SortBy.Trim();
        q.SortDirection = string.Equals(q.SortDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "desc" : "asc";
    }

    private static string NormalizeStatus(string? value)
    {
        var status = string.IsNullOrWhiteSpace(value) ? "ACTIVE" : value.Trim().ToUpperInvariant();
        return status is "ACTIVE" or "INACTIVE" ? status : throw new ArgumentException("สถานะต้องเป็น ACTIVE หรือ INACTIVE");
    }
}
