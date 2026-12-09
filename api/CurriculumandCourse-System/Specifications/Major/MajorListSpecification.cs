using CurriculumandCourse_System.Models.DTOs.Common;
using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.Major;

namespace CurriculumandCourse_System.Specifications.Major;

public sealed class MajorListSpecification
    : BaseSpecification<CurriculumManagement.Models.Major, MajorDto>
{
    public MajorListSpecification(MajorQueryParams query)
        : base(m =>
            (!query.CurriculumId.HasValue ||
             m.CurriculumId == query.CurriculumId.Value) &&
            (!query.MajorMasterId.HasValue || m.MajorMasterId == query.MajorMasterId.Value) &&
            (string.IsNullOrWhiteSpace(query.Status) ||
             m.Status == query.Status))
    {
        // ค้นหาหลายคำ: ทุกคำต้องพบในรหัส/ชื่อสาขา หรือรหัส/ชื่อ/ปีหลักสูตร
        AddCriteria(SearchTerms.MatchAll<CurriculumManagement.Models.Major>(query.Search, term => m =>
            m.MajorCode.Contains(term) ||
            m.MajorNameTh.Contains(term) ||
            (m.MajorNameEn != null && m.MajorNameEn.Contains(term)) ||
            m.Curriculum.CurriculumCode.Contains(term) ||
            m.Curriculum.CurriculumNameTh.Contains(term) ||
            m.Curriculum.CurriculumYear.ToString().Contains(term)));

        switch (query.Sort)
        {
            case "orderDesc":
                ApplyOrderByDescending(m => m.SortOrder);
                break;
            case "nameAsc":
                ApplyOrderBy(m => m.MajorNameTh);
                break;
            case "nameDesc":
                ApplyOrderByDescending(m => m.MajorNameTh);
                break;
            case "creditsAsc":
                ApplyOrderBy(m => m.MinTotalCredits);
                break;
            case "creditsDesc":
                ApplyOrderByDescending(m => m.MinTotalCredits);
                break;
            default:
                ApplyOrderBy(m => m.SortOrder);
                break;
        }

        ApplyPaging(query.Skip(), query.PageSize);

        ApplySelect(m => new MajorDto
        {
            MajorId = m.MajorId,
            CurriculumId = m.CurriculumId,
            MajorMasterId = m.MajorMasterId,
            MajorCode = m.MajorCode,
            CurriculumCode = m.Curriculum.CurriculumCode,
            CurriculumNameTh = m.Curriculum.CurriculumNameTh,
            CurriculumYear = m.Curriculum.CurriculumYear,
            MajorNameTh = m.MajorNameTh,
            MajorNameEn = m.MajorNameEn,
            Description = m.Description,
            CareerFilePaths = m.CareerFilePaths,
            Tqf2FilePaths = m.Curriculum.Tqf2FilePaths,
            MinTotalCredits = m.MinTotalCredits,
            Status = m.Status,
            SortOrder = m.SortOrder
        });
    }
}
