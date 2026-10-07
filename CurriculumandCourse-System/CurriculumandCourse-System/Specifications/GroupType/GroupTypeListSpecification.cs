using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.GroupType;

namespace CurriculumandCourse_System.Specifications.GroupType;

public sealed class GroupTypeListSpecification
    : BaseSpecification<CurriculumManagement.Models.GroupType, GroupTypeDto>
{
    public GroupTypeListSpecification(GroupTypeQueryParams query)
        : base(x =>
            (!query.ComponentTypeId.HasValue ||
                x.ComponentTypeId == query.ComponentTypeId.Value) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
                x.GroupTypeNameTh.Contains(query.Search)))
    {
        switch (query.Sort)
        {
            case "orderDesc":
                ApplyOrderByDescending(x => x.SortOrder);
                break;

            case "nameAsc":
                ApplyOrderBy(x => x.GroupTypeNameTh);
                break;

            case "nameDesc":
                ApplyOrderByDescending(x => x.GroupTypeNameTh);
                break;

            default:
                ApplyOrderBy(x => x.SortOrder);
                break;
        }

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        ApplyPaging((pageIndex - 1) * pageSize, pageSize);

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
