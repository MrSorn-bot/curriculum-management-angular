namespace CurriculumandCourse_System.Models.DTOs.User;

public sealed class UserQueryParams
{
    public string? Role { get; set; }
    public bool? IsActive { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }

    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
