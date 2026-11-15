using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;

public sealed class CourseCodeRequestQueryParams : PagingQueryParams
{
    public string? Search { get; set; }
    public int? CourseId { get; set; }
    public string? Status { get; set; }
    public string Sort { get; set; } = "requestDateDesc";
}
