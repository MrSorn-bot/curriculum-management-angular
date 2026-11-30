using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.GroupType;

public sealed class GroupTypeQueryParams : PagingQueryParams
{
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int? ComponentTypeId { get; set; }
}
