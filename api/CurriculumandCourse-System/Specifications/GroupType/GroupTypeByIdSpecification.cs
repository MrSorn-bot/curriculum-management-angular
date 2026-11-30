using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.GroupType;

namespace CurriculumandCourse_System.Specifications.GroupType;

public sealed class GroupTypeByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.GroupType, GroupTypeDto>
{
    public GroupTypeByIdSpecification(int id)
        : base(x => x.GroupTypeId == id)
    {
        ApplySelect(x => new GroupTypeDto
        {
            GroupTypeId = x.GroupTypeId,
            ComponentTypeId = x.ComponentTypeId,
            ComponentTypeNameTh = x.ComponentType != null
                ? x.ComponentType.ComponentTypeNameTh
                : string.Empty,
            GroupTypeNameTh = x.GroupTypeNameTh,
            SortOrder = x.SortOrder,
            IsCopyAllowed = x.IsCopyAllowed,
            IsCore = x.IsCore,
            EffectiveCopyAllowed = x.IsCopyAllowed || (x.ComponentType != null && x.ComponentType.IsCopyAllowed)
        });
    }
}
