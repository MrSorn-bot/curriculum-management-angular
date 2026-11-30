using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.Major;

public sealed class CreateMajorDto
{
    [Range(1, int.MaxValue)]
    public int CurriculumId { get; set; }

    [Range(1, int.MaxValue)]
    public int MajorMasterId { get; set; }

    [Required]
    [MaxLength(30)]
    public string MajorCode { get; set; } = string.Empty;

    [Required]
    public string MajorNameTh { get; set; } = string.Empty;

    public string? MajorNameEn { get; set; }
    public string? Description { get; set; }

    [Range(0, int.MaxValue)]
    public int MinTotalCredits { get; set; }

    public string Status { get; set; } = "ACTIVE";
}
