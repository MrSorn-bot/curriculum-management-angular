using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.User;

public sealed class UserQueryParams : PagingQueryParams
{
    public string? Role { get; set; }
    public bool? IsActive { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }

}
