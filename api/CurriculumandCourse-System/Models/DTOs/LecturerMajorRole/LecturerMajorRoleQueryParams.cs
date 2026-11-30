using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.LecturerMajorRole;

public sealed class LecturerMajorRoleQueryParams : PagingQueryParams
{
    public int? LecturerId { get; set; }
    public int? MajorId { get; set; }
    public int? CurriculumId { get; set; }
    public string? RoleType { get; set; }
    public DateOnly? ActiveOn { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
}
