using Core.Specifications;

namespace CurriculumandCourse_System.Specifications.SpecLecturerMajorRole;

public sealed class LecturerMajorRoleDuplicateSpecification
    : BaseSpecification<CurriculumManagement.Models.LecturerMajorRole>
{
    public LecturerMajorRoleDuplicateSpecification(
        int lecturerId,
        int majorId,
        string roleType,
        DateOnly startDate,
        int? excludeLecturerMajorRoleId = null)
        : base(lmr =>
            lmr.LecturerId == lecturerId &&
            lmr.MajorId == majorId &&
            lmr.RoleType == roleType &&
            (!excludeLecturerMajorRoleId.HasValue ||
             lmr.LecturerMajorRoleId != excludeLecturerMajorRoleId.Value))
    {
    }
}
