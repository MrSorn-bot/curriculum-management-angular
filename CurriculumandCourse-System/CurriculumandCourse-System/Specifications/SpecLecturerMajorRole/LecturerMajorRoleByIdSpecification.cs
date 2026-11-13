using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

namespace CurriculumandCourse_System.Specifications.SpecLecturerMajorRole;

public sealed class LecturerMajorRoleByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.LecturerMajorRole, LecturerMajorRoleDto>
{
    public LecturerMajorRoleByIdSpecification(int id)
        : base(lmr => lmr.LecturerMajorRoleId == id)
    {
        ApplySelect(lmr => new LecturerMajorRoleDto
        {
            LecturerMajorRoleId = lmr.LecturerMajorRoleId,
            LecturerId = lmr.LecturerId,
            LecturerNameTh = lmr.Lecturer.LecturerNameTh,
            LecturerNameEn = lmr.Lecturer.LecturerNameEn,
            PrefixTh = lmr.Lecturer.PrefixTh,
            AcademicRank = lmr.Lecturer.AcademicRank,
            LecturerImagePath = lmr.Lecturer.ImagePath,
            LecturerStatus = lmr.Lecturer.Status,
            MajorId = lmr.MajorId,
            MajorNameTh = lmr.Major.MajorNameTh,
            MajorNameEn = lmr.Major.MajorNameEn,
            CurriculumId = lmr.Major.CurriculumId,
            CurriculumCode = lmr.Major.Curriculum.CurriculumCode,
            CurriculumNameTh = lmr.Major.Curriculum.CurriculumNameTh,
            RoleType = lmr.RoleType,
            StartDate = lmr.StartDate,
            Remark = lmr.Remark,
            SortOrder = lmr.SortOrder
        });
    }
}
