namespace CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

public sealed class CreateLecturerMajorRoleDto
{
    public int LecturerId { get; set; }
    public int MajorId { get; set; }
    public string RoleType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public string? Remark { get; set; }
}
