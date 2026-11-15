using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.LecturerQualification;

public sealed class LecturerQualificationQueryParams : PagingQueryParams
{
    public int? LecturerId { get; set; }
    public string? DegreeLevel { get; set; }
    public short? GraduationYear { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
}
