using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.Lecturer;

public sealed class UpdateLecturerDto
{
    public string? PrefixTh { get; set; }

    [Required]
    public string LecturerNameTh { get; set; } = string.Empty;

    public string? LecturerNameEn { get; set; }
    public string? Position { get; set; }
    public string? AcademicRank { get; set; }

    [EmailAddress]
    public string? Email { get; set; }

    public string? Phone { get; set; }

    [Required]
    public string Status { get; set; } = "ACTIVE";
}
