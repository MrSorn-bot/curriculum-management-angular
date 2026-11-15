using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.Major;

public sealed class MajorQueryParams : PagingQueryParams
{
    public string? Search { get; set; }
    public int? CurriculumId { get; set; }
    public int? MajorMasterId { get; set; }
    public string? Status { get; set; }
    public string Sort { get; set; } = "orderAsc";
}
