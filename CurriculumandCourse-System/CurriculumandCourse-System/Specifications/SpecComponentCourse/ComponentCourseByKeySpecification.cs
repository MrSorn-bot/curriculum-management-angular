using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.SpecComponentCourse;

public sealed class ComponentCourseByKeySpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentCourse>
{
    public ComponentCourseByKeySpecification(int componentGroupId, int courseId)
        : base(cc =>
            cc.ComponentGroupId == componentGroupId &&
            cc.CourseId == courseId)
    {
    }
}
