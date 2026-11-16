using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.Curriculum;

public sealed class CurriculumQueryParams : PagingQueryParams
{
    public string? Search { get; set; }
    public short? Year { get; set; }
    public string? DegreeLevel { get; set; }
    public string? Status { get; set; }
    public string Sort { get; set; } = "yearDesc";
}
