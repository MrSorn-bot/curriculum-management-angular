using Core.Specifications;

namespace CurriculumandCourse_System.Specifications.SpecLecturerQualification;

public sealed class LecturerQualificationDuplicateSpecification
    : BaseSpecification<CurriculumManagement.Models.LecturerQualification>
{
    public LecturerQualificationDuplicateSpecification(
        int lecturerId,
        string degreeLevel,
        string degreeNameTh,
        string? majorFieldTh,
        string? universityNameTh,
        short graduationYear,
        int? excludeQualificationId = null)
        : base(lq =>
            lq.LecturerId == lecturerId &&
            lq.DegreeLevel == degreeLevel &&
            lq.DegreeNameTh == degreeNameTh &&
            lq.MajorFieldTh == majorFieldTh &&
            lq.UniversityNameTh == universityNameTh &&
            lq.GraduationYear == graduationYear &&
            (!excludeQualificationId.HasValue ||
             lq.QualificationId != excludeQualificationId.Value))
    {
    }
}
