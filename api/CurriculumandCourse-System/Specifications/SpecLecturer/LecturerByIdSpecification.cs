using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.Lecturer;

namespace CurriculumandCourse_System.Specifications.SpecLecturer;

public sealed class LecturerByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.Lecturer, LecturerDto>
{
    public LecturerByIdSpecification(int id)
        : base(l => l.LecturerId == id)
    {
        ApplySelect(l => new LecturerDto
        {
            LecturerId = l.LecturerId,
            PrefixTh = l.PrefixTh,
            LecturerNameTh = l.LecturerNameTh,
            LecturerNameEn = l.LecturerNameEn,
            Position = l.Position,
            AcademicRank = l.AcademicRank,
            Email = l.Email,
            Phone = l.Phone,
            Status = l.Status,
            ImagePath = l.ImagePath
            ,RoleCount = l.LecturerMajorRoles.Count
            ,MajorCount = l.LecturerMajorRoles.Select(x => x.MajorId).Distinct().Count()
        });
    }
}
