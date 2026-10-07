namespace CurriculumandCourse_System.Models.DTOs.ComponentGroup;

public sealed class ComponentGroupQueryParams
{
    public int? CurriculumId { get; set; }
    public int? MajorId { get; set; }
    public int? ComponentTypeId { get; set; }
    public int? GroupTypeId { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
