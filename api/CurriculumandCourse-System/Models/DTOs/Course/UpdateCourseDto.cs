namespace CurriculumandCourse_System.Models.DTOs.Course;

public sealed class UpdateCourseDto
{
    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
    public int CourseCategoryId { get; set; }

    public string? CourseCode { get; set; }

    public string CourseNameTh { get; set; } = string.Empty;

    public string? CourseNameEn { get; set; }

    public int? CourseYear { get; set; }

    public int Credit { get; set; }

    public int LectureHours { get; set; }

    public int PracticeHours { get; set; }

    public int SelfStudyHours { get; set; }

    public string? DescriptionTh { get; set; }

    public string? DescriptionEn { get; set; }

    public string Status { get; set; } = "ACTIVE";

    public byte CourseType { get; set; }
 

}
