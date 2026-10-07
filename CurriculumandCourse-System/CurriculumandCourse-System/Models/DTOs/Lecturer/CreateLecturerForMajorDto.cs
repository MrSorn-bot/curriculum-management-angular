using CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

namespace CurriculumandCourse_System.Models.DTOs.Lecturer;

/// <summary>Creates a lecturer and the role in the major identified by the route.</summary>
public sealed class CreateLecturerForMajorDto : CreateLecturerDto
{
    public string RoleType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public string? Remark { get; set; }
}
