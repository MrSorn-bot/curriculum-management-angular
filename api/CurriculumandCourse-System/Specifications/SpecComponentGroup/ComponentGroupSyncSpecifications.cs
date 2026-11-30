using Core.Specifications;
namespace CurriculumandCourse_System.Specifications.SpecComponentGroup;

public sealed class GroupTypesForComponentTypeSyncSpecification
    : BaseSpecification<CurriculumManagement.Models.GroupType>
{
    public GroupTypesForComponentTypeSyncSpecification(int componentTypeId)
        : base(x => x.ComponentTypeId == componentTypeId)
    {
        ApplyOrderBy(x => x.SortOrder);
    }
}

public sealed class GroupTypesByIdsSyncSpecification
    : BaseSpecification<CurriculumManagement.Models.GroupType>
{
    public GroupTypesByIdsSyncSpecification(IReadOnlyCollection<int> groupTypeIds)
        : base(x => groupTypeIds.Contains(x.GroupTypeId))
    {
        ApplyOrderBy(x => x.SortOrder);
    }
}

public sealed class ComponentTypeByNameSyncSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentType>
{
    public ComponentTypeByNameSyncSpecification(string name)
        : base(x => x.ComponentTypeNameTh == name) { }
}

public sealed class ComponentGroupByMajorAndGroupTypeSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentGroup>
{
    public ComponentGroupByMajorAndGroupTypeSpecification(int majorId, int groupTypeId, int? excludeId = null)
        : base(x => x.MajorId == majorId && x.GroupTypeId == groupTypeId &&
                    (!excludeId.HasValue || x.ComponentGroupId != excludeId.Value)) { }
}

public sealed class ActiveCurriculumsForSyncSpecification
    : BaseSpecification<CurriculumManagement.Models.Curriculum>
{
    public ActiveCurriculumsForSyncSpecification()
        : base(x => x.Status == "ACTIVE")
    {
        ApplyOrderBy(x => x.CurriculumCode);
    }
}

public sealed class MajorsForCurriculumsSyncSpecification
    : BaseSpecification<CurriculumManagement.Models.Major>
{
    public MajorsForCurriculumsSyncSpecification(IReadOnlyCollection<int> curriculumIds)
        : base(x => curriculumIds.Contains(x.CurriculumId))
    {
        ApplyOrderBy(x => x.SortOrder);
    }
}

public sealed class MajorsByIdsSyncSpecification
    : BaseSpecification<CurriculumManagement.Models.Major>
{
    public MajorsByIdsSyncSpecification(IReadOnlyCollection<int> majorIds)
        : base(x => majorIds.Contains(x.MajorId))
    {
    }
}

public sealed class ComponentGroupsForMajorsSyncSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentGroup>
{
    public ComponentGroupsForMajorsSyncSpecification(IReadOnlyCollection<int> majorIds)
        : base(x => majorIds.Contains(x.MajorId))
    {
        AddInclude(x => x.GroupType);
    }
}
