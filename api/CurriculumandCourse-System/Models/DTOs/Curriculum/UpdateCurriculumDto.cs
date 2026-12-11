using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.Curriculum;

public sealed class UpdateCurriculumDto
{
    [Required]
    public string CurriculumCode { get; set; } = string.Empty;

    [Required]
    public string CurriculumNameTh { get; set; } = string.Empty;

    public string? CurriculumNameEn { get; set; }

    [Range(2400, 3000)]
    public short CurriculumYear { get; set; }

    /// <summary>Left out (null): the curriculum keeps its current type, so older clients cannot reset it.</summary>
    [RegularExpression("^(NEW|REVISED)$", ErrorMessage = "CurriculumType must be NEW or REVISED.")]
    public string? CurriculumType { get; set; }

    public short StartAcademicYear { get; set; }

    public DateOnly? CouncilApprovalDate { get; set; }

    [Required]
    [RegularExpression("^(BACHELOR|MASTER|DOCTORATE)$", ErrorMessage = "DegreeLevel must be BACHELOR, MASTER, or DOCTORATE.")]
    public string DegreeLevel { get; set; } = "BACHELOR";

    public string? DegreeNameTh { get; set; }
    public string? DegreeNameEn { get; set; }
    public string? DegreeAbbrTh { get; set; }
    public string? DegreeAbbrEn { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public string? Description { get; set; }
}
