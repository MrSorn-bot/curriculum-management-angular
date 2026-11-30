namespace CurriculumandCourse_System.Models.DTOs.Lecturer;

public class LecturerDto
{
    public int LecturerId { get; init; }
    public string? PrefixTh { get; init; }
    public string LecturerNameTh { get; init; } = string.Empty;
    public string? LecturerNameEn { get; init; }
    public string? Position { get; init; }
    public string? AcademicRank { get; init; }
    public string? Email { get; init; }
    public string? Phone { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? ImagePath { get; init; }
    public int RoleCount { get; init; }
    public int MajorCount { get; init; }
}
