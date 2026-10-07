using Core.Interfaces;
using CurriculumManagement.Models;
using CurriculumandCourse_System.Models.DTOs.Curriculum;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Specifications.Curriculum;
using CurriculumandCourse_System.Models.DTOs.Common;

namespace CurriculumandCourse_System.Services;

public sealed class CurriculumService : ICurriculumService
{
    private readonly IGenericRepository<CurriculumManagement.Models.Curriculum> _repository;

    public CurriculumService(IGenericRepository<CurriculumManagement.Models.Curriculum> repository)
    {
        _repository = repository;
    }

    public async Task<PagedResult<CurriculumDto>> GetAllAsync(
        CurriculumQueryParams query,
        CancellationToken cancellationToken = default)
    {
        var spec = new CurriculumListSpecification(query);
        var data = await _repository.ListAsync<CurriculumDto>(spec, cancellationToken);
        var totalCount = await _repository.CountAsync(spec, cancellationToken);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        return new PagedResult<CurriculumDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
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

        _repository.Delete(entity);
        await _repository.SaveChangesAsync(cancellationToken);
        return true;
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
            throw new InvalidOperationException(
                $"Curriculum code '{code}' for year {year} already exists.");
    }

    private static string NormalizeDegreeLevel(string? degreeLevel)
    {
        var value = string.IsNullOrWhiteSpace(degreeLevel)
            ? "BACHELOR"
            : degreeLevel.Trim().ToUpperInvariant();

        if (value is not ("BACHELOR" or "MASTER" or "DOCTORATE"))
            throw new ArgumentException("DegreeLevel must be BACHELOR, MASTER, or DOCTORATE.");

        return value;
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
}
