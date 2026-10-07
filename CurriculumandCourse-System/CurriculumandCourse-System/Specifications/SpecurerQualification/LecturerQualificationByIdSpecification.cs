using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.LecturerQualification;

namespace CurriculumandCourse_System.Specifications.SpecLecturerQualification;

public sealed class LecturerQualificationByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.LecturerQualification, LecturerQualificationDto>
{
    public LecturerQualificationByIdSpecification(int id)
        : base(lq => lq.QualificationId == id)
    {
        ApplySelect(lq => new LecturerQualificationDto
        {
            QualificationId = lq.QualificationId,
            LecturerId = lq.LecturerId,
            LecturerNameTh = lq.Lecturer.LecturerNameTh,
            LecturerNameEn = lq.Lecturer.LecturerNameEn,
            DegreeLevel = lq.DegreeLevel,
            DegreeNameTh = lq.DegreeNameTh,
            DegreeNameEn = lq.DegreeNameEn,
            MajorFieldTh = lq.MajorFieldTh,
            MajorFieldEn = lq.MajorFieldEn,
            UniversityNameTh = lq.UniversityNameTh,
            UniversityNameEn = lq.UniversityNameEn,
            GraduationYear = lq.GraduationYear,
            Remark = lq.Remark
        });
    }
}
