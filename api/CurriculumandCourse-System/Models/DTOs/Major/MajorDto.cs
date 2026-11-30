namespace CurriculumandCourse_System.Models.DTOs.Major;

public sealed class MajorDto
{
    public int MajorId { get; set; }

    public int CurriculumId { get; set; }
    public int MajorMasterId { get; set; }
    public string MajorCode { get; set; } = string.Empty;
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumNameTh { get; set; } = string.Empty;
    public short CurriculumYear { get; set; }
    public string MajorNameTh { get; set; } = string.Empty;
    public string? MajorNameEn { get; set; }
    public string? Description { get; set; }
    public string? CareerFilePaths { get; set; }
    /// <summary>Read-only: มคอ.2 files of the major's curriculum (uploaded at curriculum level).</summary>
    public string? Tqf2FilePaths { get; set; }
    public int MinTotalCredits { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public int SortOrder { get; set; }
}
