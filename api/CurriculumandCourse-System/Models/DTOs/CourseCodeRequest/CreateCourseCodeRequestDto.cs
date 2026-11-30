using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;

public sealed class CreateCourseCodeRequestDto
{
    [Range(1, int.MaxValue)]
    public int CourseId { get; set; }

    [Required]
    public string RequesterUnit { get; set; } = string.Empty;
    public DateTime? RequestDate { get; set; }
    public string? SourceDetail { get; set; }
    public string? Remark { get; set; }
}
