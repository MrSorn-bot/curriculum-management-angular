namespace CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;

public sealed class CourseCodeRequestDto
{
    public int CourseCodeRequestId { get; init; }
    public int CourseId { get; init; }
    public string? CourseCode { get; init; }
    public string? CourseNameTh { get; init; }
    public int? CourseYear { get; init; }
    public string? RequesterUnit { get; init; }
    public DateTime? RequestDate { get; init; }
    public string? SourceDetail { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? Remark { get; init; }
}

/// <summary>A course placed in a major's component groups, i.e. used by that major's curriculum.</summary>
public sealed class CourseCurriculumUsageDto
{
    public int CourseId { get; init; }
    public string? CourseCode { get; init; }
    public string CourseNameTh { get; init; } = string.Empty;
    public int? CourseYear { get; init; }
    public int MajorId { get; init; }
    public string MajorNameTh { get; init; } = string.Empty;
    public int CurriculumId { get; init; }
    public string CurriculumCode { get; init; } = string.Empty;
    public string CurriculumNameTh { get; init; } = string.Empty;
    public short CurriculumYear { get; init; }
}
