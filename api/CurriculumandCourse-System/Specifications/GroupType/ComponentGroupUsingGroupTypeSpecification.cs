using Core.Specifications;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.GroupType;

public sealed class ComponentGroupUsingGroupTypeSpecification
    : BaseSpecification<ComponentGroup>
{
    public ComponentGroupUsingGroupTypeSpecification(int groupTypeId)
        : base(x => x.GroupTypeId == groupTypeId)
    {
    }
}
