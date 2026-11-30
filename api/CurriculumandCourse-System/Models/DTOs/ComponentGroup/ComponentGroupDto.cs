namespace CurriculumandCourse_System.Models.DTOs.ComponentGroup;

public sealed class ComponentGroupDto
{
    public int ComponentGroupId { get; init; }

    public int MajorId { get; init; }
    public string MajorNameTh { get; init; } = string.Empty;

    public int CurriculumId { get; init; }
    public string CurriculumCode { get; init; } = string.Empty;
    public string CurriculumNameTh { get; init; } = string.Empty;
    public int ComponentTypeId { get; init; }
    public string ComponentTypeNameTh { get; init; } = string.Empty;
    public bool IsFreeElective { get; init; }

    public int GroupTypeId { get; init; }
    public string GroupTypeNameTh { get; init; } = string.Empty;

    public int MinCredits { get; init; }
    public int SortOrder { get; init; }
}
