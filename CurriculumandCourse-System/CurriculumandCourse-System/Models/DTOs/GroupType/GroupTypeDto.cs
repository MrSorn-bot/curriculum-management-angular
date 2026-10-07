namespace CurriculumandCourse_System.Models.DTOs.GroupType;

public sealed class GroupTypeDto
{
    public int GroupTypeId { get; set; }

    public int ComponentTypeId { get; set; }

    public string ComponentTypeNameTh { get; set; } = string.Empty;
    public string GroupTypeNameTh { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsCopyAllowed { get; set; }
    public bool IsCore { get; set; }
    public bool EffectiveCopyAllowed { get; set; }
}
