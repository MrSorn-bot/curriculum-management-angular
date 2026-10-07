namespace CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

public sealed class LecturerMajorRoleQueryParams
{
    public int? LecturerId { get; set; }
    public int? MajorId { get; set; }
    public int? CurriculumId { get; set; }
    public string? RoleType { get; set; }
    public DateOnly? ActiveOn { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
