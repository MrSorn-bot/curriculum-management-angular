using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.SpecLecturerQualification;

public sealed class LecturerQualificationUsingLecturerSpecification
    : BaseSpecification<LecturerQualification>
{
    public LecturerQualificationUsingLecturerSpecification(int lecturerId)
        : base(x => x.LecturerId == lecturerId)
    {
    }
}
