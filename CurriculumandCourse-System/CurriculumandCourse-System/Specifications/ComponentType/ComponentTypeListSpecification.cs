using CurriculumandCourse_System.Models.DTOs.Common;
using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.ComponentType;

namespace CurriculumandCourse_System.Specifications.ComponentType;

public sealed class ComponentTypeListSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentType, ComponentTypeDto>
{
    public ComponentTypeListSpecification(ComponentTypeQueryParams query)
        : base(x =>
            string.IsNullOrWhiteSpace(query.Search) ||
            x.ComponentTypeNameTh.Contains(query.Search))
    {
        switch (query.Sort)
        {
            case "orderDesc":
                ApplyOrderByDescending(x => x.SortOrder);
                break;
            case "nameAsc":
                ApplyOrderBy(x => x.ComponentTypeNameTh);
                break;
            case "nameDesc":
                ApplyOrderByDescending(x => x.ComponentTypeNameTh);
                break;
            default:
                ApplyOrderBy(x => x.SortOrder);
                break;
        }


        ApplyPaging(query.Skip(), query.PageSize);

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
