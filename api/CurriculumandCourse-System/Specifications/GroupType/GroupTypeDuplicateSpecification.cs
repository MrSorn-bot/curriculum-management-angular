using Core.Specifications;

namespace CurriculumandCourse_System.Specifications.GroupType;

public sealed class GroupTypeDuplicateSpecification
    : BaseSpecification<CurriculumManagement.Models.GroupType>
{
    public GroupTypeDuplicateSpecification(
        int componentTypeId,
        string groupTypeNameTh,
        int sortOrder,
        int? excludeGroupTypeId = null)
        : base(x =>
            x.ComponentTypeId == componentTypeId &&
            (
                x.GroupTypeNameTh == groupTypeNameTh
            ) &&
            (!excludeGroupTypeId.HasValue ||
                x.GroupTypeId != excludeGroupTypeId.Value))
    {
    }
}
