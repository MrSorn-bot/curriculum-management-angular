namespace CurriculumandCourse_System.Models.DTOs.ComponentType;

public sealed class ComponentTypeDto
{
    public int ComponentTypeId { get; set; }
    public string ComponentTypeNameTh { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsCopyAllowed { get; set; }
    public bool IsFreeElective { get; set; }
}
