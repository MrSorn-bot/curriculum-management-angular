namespace CurriculumandCourse_System.Models.DTOs.Lecturer;

public sealed class LecturerQueryParams
{
    public string? Status { get; set; }
    public string? Position { get; set; }
    public string? AcademicRank { get; set; }
    public int? MajorId { get; set; }
    public string? RoleType { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }

    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
