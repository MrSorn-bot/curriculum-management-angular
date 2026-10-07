namespace CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;

public sealed class CourseCodeRequestDto
{
    public int CourseCodeRequestId { get; init; }
    public int CourseId { get; init; }
    public string? CourseCode { get; init; }
    public string? CourseNameTh { get; init; }
    public string? RequesterUnit { get; init; }
    public DateTime? RequestDate { get; init; }
    public string? SourceDetail { get; init; }
    public string Status { get; init; } = string.Empty;
    public string? Remark { get; init; }
}
