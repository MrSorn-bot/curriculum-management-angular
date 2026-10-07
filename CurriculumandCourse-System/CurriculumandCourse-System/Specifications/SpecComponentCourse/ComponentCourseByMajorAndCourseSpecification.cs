using Core.Specifications;
using CurriculumManagement.Models;
namespace CurriculumandCourse_System.Specifications.SpecComponentCourse;
public sealed class ComponentCourseByMajorAndCourseSpecification : BaseSpecification<ComponentCourse>
{
    public ComponentCourseByMajorAndCourseSpecification(int majorId, int courseId) : base(x => x.CourseId == courseId && x.ComponentGroup.MajorId == majorId) { }
}
