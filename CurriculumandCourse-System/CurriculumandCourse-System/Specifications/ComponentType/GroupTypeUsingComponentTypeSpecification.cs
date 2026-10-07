using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.ComponentType;

public sealed class GroupTypeUsingComponentTypeSpecification
    : BaseSpecification<CurriculumManagement.Models.GroupType>
{
    public GroupTypeUsingComponentTypeSpecification(int componentTypeId)
        : base(x => x.ComponentTypeId == componentTypeId)
    {
    }
}
