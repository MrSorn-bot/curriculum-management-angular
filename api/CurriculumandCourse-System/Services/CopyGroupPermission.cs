using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Services;

/// <summary>The single source of truth for copy eligibility.</summary>
public static class CopyGroupPermission
{
    public static bool CanCopyGroup(ComponentGroup group) => CanCopyGroup(group.GroupType);
    public static bool CanCopyGroup(GroupType groupType) =>
        groupType.IsCore || groupType.IsCopyAllowed || groupType.ComponentType?.IsCopyAllowed == true;
}
