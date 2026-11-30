using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.SpecComponentCourse;

public sealed class ComponentCoursesByGroupSpecification
    : BaseSpecification<ComponentCourse>
{
    public ComponentCoursesByGroupSpecification(int componentGroupId)
        : base(componentCourse => componentCourse.ComponentGroupId == componentGroupId)
    {
        AddInclude(componentCourse => componentCourse.Course);
    }
}
