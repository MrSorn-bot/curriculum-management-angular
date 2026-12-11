namespace CurriculumandCourse_System.Models.DTOs.Curriculum;

public sealed class CurriculumDto
{
    public int CurriculumId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumNameTh { get; set; } = string.Empty;
    public string? CurriculumNameEn { get; set; }
    public short CurriculumYear { get; set; }
    public string CurriculumType { get; set; } = "NEW";
    public short StartAcademicYear { get; set; }
    public DateOnly? CouncilApprovalDate { get; set; }
    public string DegreeLevel { get; set; } = "BACHELOR";
    public string? DegreeNameTh { get; set; }
    public string? DegreeNameEn { get; set; }
    public string? DegreeAbbrTh { get; set; }
    public string? DegreeAbbrEn { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public string? Description { get; set; }
    public string? Tqf2FilePaths { get; set; }
}
