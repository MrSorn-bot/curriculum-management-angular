using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.ComponentType;

namespace CurriculumandCourse_System.Specifications.ComponentType;

public sealed class ComponentTypeByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentType, ComponentTypeDto>
{
    public ComponentTypeByIdSpecification(int id)
        : base(x => x.ComponentTypeId == id)
    {
        ApplySelect(x => new ComponentTypeDto
        {
            ComponentTypeId = x.ComponentTypeId,
            ComponentTypeNameTh = x.ComponentTypeNameTh,
            SortOrder = x.SortOrder,
            IsCopyAllowed = x.IsCopyAllowed,
            IsFreeElective = x.IsFreeElective
        });
    }
}
