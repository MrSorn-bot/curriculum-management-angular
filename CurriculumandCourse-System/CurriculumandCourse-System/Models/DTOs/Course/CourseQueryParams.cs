namespace CurriculumandCourse_System.Models.DTOs.Course;

public sealed class CourseQueryParams
{
    public int? MajorMasterId { get; set; }
    public int? CourseCategoryId { get; set; }
    public string? Status { get; set; }
    public byte? CourseType { get; set; }
    public int? CourseYear { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }

    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
