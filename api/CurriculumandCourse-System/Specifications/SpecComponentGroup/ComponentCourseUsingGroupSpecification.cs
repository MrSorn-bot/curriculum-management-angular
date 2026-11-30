using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.SpecComponentGroup;

public sealed class ComponentCourseUsingGroupSpecification
    : BaseSpecification<ComponentCourse>
{
    public ComponentCourseUsingGroupSpecification(int componentGroupId)
        : base(c => c.ComponentGroupId == componentGroupId)
    {
    }
}
