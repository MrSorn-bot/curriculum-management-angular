namespace CurriculumandCourse_System.Models.DTOs.ComponentCourse;

public sealed class ComponentCourseDto
{
    public int ComponentGroupId { get; init; }
    public int CourseId { get; init; }
    public int? CourseYear { get; init; }

    public string? CourseCode { get; init; }
    public string CourseNameTh { get; init; } = string.Empty;
    public string? CourseNameEn { get; init; }
    public int Credit { get; init; }
    public int LectureHours { get; init; }
    public int PracticeHours { get; init; }
    public int SelfStudyHours { get; init; }
    public int CourseCategoryId { get; init; }
    public string CourseCategoryNameTh { get; init; } = string.Empty;
    public int MajorMasterId { get; init; }
    public string MajorMasterNameTh { get; init; } = string.Empty;
    public string CourseStatus { get; init; } = string.Empty;
    public byte CourseType { get; init; }

    public int GroupTypeId { get; init; }
    public string GroupTypeNameTh { get; init; } = string.Empty;
    public int ComponentGroupMinCredits { get; init; }

    public int ComponentTypeId { get; init; }
    public string ComponentTypeNameTh { get; init; } = string.Empty;

    public int MajorId { get; init; }
    public string MajorNameTh { get; init; } = string.Empty;

    public int CurriculumId { get; init; }
    public string CurriculumCode { get; init; } = string.Empty;
    public string CurriculumNameTh { get; init; } = string.Empty;
}
