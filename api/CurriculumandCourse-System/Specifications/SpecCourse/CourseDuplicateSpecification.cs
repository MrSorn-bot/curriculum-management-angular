using Core.Specifications;

namespace CurriculumandCourse_System.Specifications.SpecCourse;

public sealed class CourseDuplicateSpecification
    : BaseSpecification<CurriculumManagement.Models.Course>
{
    public CourseDuplicateSpecification(string courseCode, int? courseYear, int? excludeCourseId = null)
        : base(c =>
            c.CourseCode == courseCode &&
            c.CourseYear == courseYear &&
            (!excludeCourseId.HasValue || c.CourseId != excludeCourseId.Value))
    {
    }
}
