namespace CurriculumandCourse_System.Models.DTOs.GroupType;

public sealed class GroupTypeQueryParams
{
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int? ComponentTypeId { get; set; }
}
