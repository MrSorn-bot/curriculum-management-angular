using CurriculumandCourse_System.Models.DTOs.Common;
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
            (string.IsNullOrWhiteSpace(query.Status) || c.Status == query.Status))
    {
        // ค้นหาหลายคำ: ทุกคำต้องพบในรหัส / ชื่อ / ปีหลักสูตร
        AddCriteria(SearchTerms.MatchAll<CurriculumManagement.Models.Curriculum>(query.Search, term => c =>
            c.CurriculumCode.Contains(term) ||
            c.CurriculumNameTh.Contains(term) ||
            (c.CurriculumNameEn != null && c.CurriculumNameEn.Contains(term)) ||
            c.CurriculumYear.ToString().Contains(term)));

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

        ApplyPaging(query.Skip(), query.PageSize);

        ApplySelect(c => new CurriculumDto
        {
            CurriculumId = c.CurriculumId,
            CurriculumCode = c.CurriculumCode,
            CurriculumNameTh = c.CurriculumNameTh,
            CurriculumNameEn = c.CurriculumNameEn,
            CurriculumYear = c.CurriculumYear,
            CurriculumType = c.CurriculumType,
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
