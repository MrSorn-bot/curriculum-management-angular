using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.Major;

namespace CurriculumandCourse_System.Specifications.Major;

public sealed class MajorByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.Major, MajorDto>
{
    public MajorByIdSpecification(int id)
        : base(m => m.MajorId == id)
    {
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
