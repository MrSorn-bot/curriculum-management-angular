using Core.Specifications;
using CurriculumManagement.Models;
using CurriculumandCourse_System.Models.DTOs.Curriculum;

namespace CurriculumandCourse_System.Specifications.Curriculum;

public sealed class CurriculumListSpecification : BaseSpecification<CurriculumManagement.Models.Curriculum, CurriculumDto>
{
    public CurriculumListSpecification(CurriculumQueryParams query)
        : base(c =>
            (!query.Year.HasValue || c.CurriculumYear == query.Year.Value) &&
            (string.IsNullOrWhiteSpace(query.DegreeLevel) || c.DegreeLevel == query.DegreeLevel) &&
            (string.IsNullOrWhiteSpace(query.Status) || c.Status == query.Status) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             c.CurriculumCode.Contains(query.Search) ||
             c.CurriculumNameTh.Contains(query.Search) ||
             (c.CurriculumNameEn != null && c.CurriculumNameEn.Contains(query.Search))))
    {
        switch (query.Sort)
        {
            case "codeAsc":
                ApplyOrderBy(c => c.CurriculumCode);
                break;
            case "codeDesc":
                ApplyOrderByDescending(c => c.CurriculumCode);
                break;
            case "yearAsc":
                ApplyOrderBy(c => c.CurriculumYear);
                break;
            case "nameAsc":
                ApplyOrderBy(c => c.CurriculumNameTh);
                break;
            default:
                ApplyOrderByDescending(c => c.CurriculumYear);
                break;
        }

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;
        ApplyPaging((pageIndex - 1) * pageSize, pageSize);

        ApplySelect(c => new CurriculumDto
        {
            CurriculumId = c.CurriculumId,
            CurriculumCode = c.CurriculumCode,
            CurriculumNameTh = c.CurriculumNameTh,
            CurriculumNameEn = c.CurriculumNameEn,
            CurriculumYear = c.CurriculumYear,
            StartAcademicYear = c.StartAcademicYear,
            CouncilApprovalDate = c.CouncilApprovalDate,
            DegreeLevel = c.DegreeLevel,
            DegreeNameTh = c.DegreeNameTh,
            DegreeNameEn = c.DegreeNameEn,
            DegreeAbbrTh = c.DegreeAbbrTh,
            DegreeAbbrEn = c.DegreeAbbrEn,
            Status = c.Status,
            Description = c.Description,
            Tqf2FilePaths = c.Tqf2FilePaths
        });
    }
}
