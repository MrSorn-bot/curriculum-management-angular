namespace CurriculumandCourse_System.Models.DTOs.LecturerQualification;

public sealed class LecturerQualificationDto
{
    public int QualificationId { get; set; }

    public int LecturerId { get; set; }
    public string LecturerNameTh { get; set; } = string.Empty;
    public string? LecturerNameEn { get; set; }

    public string DegreeLevel { get; set; } = string.Empty;
    public string DegreeNameTh { get; set; } = string.Empty;
    public string? DegreeNameEn { get; set; }
    public string? MajorFieldTh { get; set; }
    public string? MajorFieldEn { get; set; }
    public string? UniversityNameTh { get; set; }
    public string? UniversityNameEn { get; set; }
    public short GraduationYear { get; set; }
    public string? Remark { get; set; }
}
