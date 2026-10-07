using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.ComponentGroup;

namespace CurriculumandCourse_System.Specifications.SpecComponentGroup;

public sealed class ComponentGroupListSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentGroup, ComponentGroupDto>
{
    public ComponentGroupListSpecification(ComponentGroupQueryParams query)
        : base(g =>
            (!query.CurriculumId.HasValue || g.Major.CurriculumId == query.CurriculumId.Value) &&
            (!query.MajorId.HasValue || g.MajorId == query.MajorId.Value) &&
            (!query.ComponentTypeId.HasValue || g.GroupType.ComponentTypeId == query.ComponentTypeId.Value) &&
            (!query.GroupTypeId.HasValue || g.GroupTypeId == query.GroupTypeId.Value) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             g.GroupType.GroupTypeNameTh.Contains(query.Search) ||
             g.GroupType.ComponentType!.ComponentTypeNameTh.Contains(query.Search)))
    {
        var sortBy = query.SortBy ?? query.Sort;
        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        switch (sortBy)
        {
            case "sortOrder": if (descending) ApplyOrderByDescending(g => g.SortOrder); else ApplyOrderBy(g => g.SortOrder); break;
            case "groupTypeNameTh": if (descending) ApplyOrderByDescending(g => g.GroupType.GroupTypeNameTh); else ApplyOrderBy(g => g.GroupType.GroupTypeNameTh); break;
            case "componentTypeNameTh": if (descending) ApplyOrderByDescending(g => g.GroupType.ComponentType!.ComponentTypeNameTh); else ApplyOrderBy(g => g.GroupType.ComponentType!.ComponentTypeNameTh); break;
            case "minCredits": if (descending) ApplyOrderByDescending(g => g.MinCredits); else ApplyOrderBy(g => g.MinCredits); break;
            case "orderDesc": ApplyOrderByDescending(g => g.SortOrder); break;
            case "creditsAsc": ApplyOrderBy(g => g.MinCredits); break;
            case "creditsDesc": ApplyOrderByDescending(g => g.MinCredits); break;
            case "groupTypeAsc": ApplyOrderBy(g => g.GroupType.GroupTypeNameTh); break;
            case "groupTypeDesc": ApplyOrderByDescending(g => g.GroupType.GroupTypeNameTh); break;
            default: ApplyOrderBy(g => g.SortOrder); break;
        }
        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;
        ApplyPaging((pageIndex - 1) * pageSize, pageSize);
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
