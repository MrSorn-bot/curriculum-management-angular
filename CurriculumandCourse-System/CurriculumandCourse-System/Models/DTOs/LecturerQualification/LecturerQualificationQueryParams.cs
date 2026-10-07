namespace CurriculumandCourse_System.Models.DTOs.LecturerQualification;

public sealed class LecturerQualificationQueryParams
{
    public int? LecturerId { get; set; }
    public string? DegreeLevel { get; set; }
    public short? GraduationYear { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
