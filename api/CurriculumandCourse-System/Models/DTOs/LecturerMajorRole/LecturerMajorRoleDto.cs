namespace CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

public sealed class LecturerMajorRoleDto
{
    public int LecturerMajorRoleId { get; set; }

    public int LecturerId { get; set; }
    public string? PrefixTh { get; set; }
    public string LecturerNameTh { get; set; } = string.Empty;
    public string? LecturerNameEn { get; set; }
    public string? AcademicRank { get; set; }
    public string? LecturerImagePath { get; set; }
    public string LecturerStatus { get; set; } = string.Empty;

    public int MajorId { get; set; }
    public string MajorNameTh { get; set; } = string.Empty;
    public string? MajorNameEn { get; set; }

    public int CurriculumId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumNameTh { get; set; } = string.Empty;
    public string RoleType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public string? Remark { get; set; }
    public int SortOrder { get; set; }
}
