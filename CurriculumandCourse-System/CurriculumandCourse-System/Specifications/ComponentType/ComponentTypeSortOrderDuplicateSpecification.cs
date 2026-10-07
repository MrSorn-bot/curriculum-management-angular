using Core.Specifications;

namespace CurriculumandCourse_System.Specifications.ComponentType;

public sealed class ComponentTypeSortOrderDuplicateSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentType>
{
    public ComponentTypeSortOrderDuplicateSpecification(
        int sortOrder,
        int? excludeComponentTypeId = null)
        : base(componentType =>
            componentType.SortOrder == sortOrder &&
            (!excludeComponentTypeId.HasValue ||
             componentType.ComponentTypeId != excludeComponentTypeId.Value))
    {
    }
}
