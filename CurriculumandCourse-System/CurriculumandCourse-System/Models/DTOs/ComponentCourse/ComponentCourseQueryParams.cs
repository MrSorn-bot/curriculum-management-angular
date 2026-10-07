namespace CurriculumandCourse_System.Models.DTOs.ComponentCourse;

public sealed class ComponentCourseQueryParams
{
    public int? CurriculumId { get; set; }
    public int? MajorId { get; set; }
    public int? ComponentTypeId { get; set; }
    public int? GroupTypeId { get; set; }
    public int? ComponentGroupId { get; set; }
    public int? CourseId { get; set; }
    public int? CourseYear { get; set; }
    public int? MajorMasterId { get; set; }
    public int? CourseCategoryId { get; set; }
    public int? Credit { get; set; }
    public string? Status { get; set; }
    public byte? CourseType { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; }

    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
