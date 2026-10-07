using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.SpecLecturer;

public sealed class LecturerMajorRoleUsingLecturerSpecification
    : BaseSpecification<LecturerMajorRole>
{
    public LecturerMajorRoleUsingLecturerSpecification(int lecturerId)
        : base(x => x.LecturerId == lecturerId)
    {
    }
}
