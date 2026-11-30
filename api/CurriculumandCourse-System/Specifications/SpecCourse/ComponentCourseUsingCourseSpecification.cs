using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.SpecCourse;

public sealed class ComponentCourseUsingCourseSpecification
    : BaseSpecification<ComponentCourse>
{
    public ComponentCourseUsingCourseSpecification(int courseId)
        : base(cc => cc.CourseId == courseId)
    {
    }
}
