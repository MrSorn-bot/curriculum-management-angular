using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;
using CurriculumandCourse_System.Models.DTOs.LecturerQualification;

namespace CurriculumandCourse_System.Models.DTOs.Lecturer;

/// <summary>Payload used when a lecturer and its child records are saved as one unit.</summary>
public sealed class SaveLecturerAggregateDto
{
    public string? PrefixTh { get; set; }
    public string LecturerNameTh { get; set; } = string.Empty;
    public string? LecturerNameEn { get; set; }
    public string? Position { get; set; }
    public string? AcademicRank { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public List<SaveLecturerQualificationDto> Qualifications { get; set; } = [];
    public List<SaveLecturerMajorRoleDto> MajorRoles { get; set; } = [];
}

public sealed class SaveLecturerQualificationDto
{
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

public sealed class SaveLecturerMajorRoleDto
{
    public int MajorId { get; set; }
    public string RoleType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public string? Remark { get; set; }
}

public sealed class LecturerDetailDto : LecturerDto
{
    public IReadOnlyList<LecturerQualificationDto> Qualifications { get; init; } = [];
    public IReadOnlyList<LecturerMajorRoleDto> MajorRoles { get; init; } = [];
}
