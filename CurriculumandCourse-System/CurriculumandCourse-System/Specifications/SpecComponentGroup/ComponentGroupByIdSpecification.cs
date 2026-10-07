using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.ComponentGroup;

namespace CurriculumandCourse_System.Specifications.SpecComponentGroup;

public sealed class ComponentGroupByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentGroup, ComponentGroupDto>
{
    public ComponentGroupByIdSpecification(int id)
        : base(g => g.ComponentGroupId == id)
    {
        ApplySelect(g => new ComponentGroupDto
        {
            ComponentGroupId = g.ComponentGroupId,
            MajorId = g.MajorId,
            MajorNameTh = g.Major.MajorNameTh,
            CurriculumId = g.Major.CurriculumId,
            CurriculumCode = g.Major.Curriculum.CurriculumCode,
            CurriculumNameTh = g.Major.Curriculum.CurriculumNameTh,
            ComponentTypeId = g.GroupType.ComponentTypeId,
            ComponentTypeNameTh = g.GroupType.ComponentType!.ComponentTypeNameTh,
            IsFreeElective = g.GroupType.ComponentType.IsFreeElective,
            GroupTypeId = g.GroupTypeId,
            GroupTypeNameTh = g.GroupType.GroupTypeNameTh,
            MinCredits = g.MinCredits,
            SortOrder = g.SortOrder
        });
    }
}
