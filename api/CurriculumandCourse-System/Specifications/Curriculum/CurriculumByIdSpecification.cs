using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.Curriculum;

namespace CurriculumandCourse_System.Specifications.Curriculum;

public sealed class CurriculumByIdSpecification : BaseSpecification<CurriculumManagement.Models.Curriculum, CurriculumDto>
{
    public CurriculumByIdSpecification(int id)
        : base(c => c.CurriculumId == id)
    {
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
