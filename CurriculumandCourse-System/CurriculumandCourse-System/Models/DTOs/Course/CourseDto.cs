namespace CurriculumandCourse_System.Models.DTOs.Course;

public sealed class CourseDto
{
    public int CourseId { get; init; }
    public int CourseCategoryId { get; init; }
    public string CourseCategoryNameTh { get; init; } = string.Empty;
    public int MajorMasterId { get; init; }
    public string? MajorMasterCode { get; init; }
    public string MajorMasterNameTh { get; init; } = string.Empty;

    public string? CourseCode { get; init; }
    public string CourseNameTh { get; init; } = string.Empty;
    public string? CourseNameEn { get; init; }

    public int? CourseYear { get; init; }

    public int Credit { get; init; }
    public int LectureHours { get; init; }
    public int PracticeHours { get; init; }
    public int SelfStudyHours { get; init; }

    public string? DescriptionTh { get; init; }
    public string? DescriptionEn { get; init; }

    public string Status { get; init; } = string.Empty;
    public byte CourseType { get; init; }

}
