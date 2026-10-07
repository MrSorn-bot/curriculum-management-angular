namespace CurriculumandCourse_System.Models.DTOs.ComponentType;

public sealed class ComponentTypeQueryParams
{
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
