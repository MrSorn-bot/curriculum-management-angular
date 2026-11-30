using CurriculumandCourse_System.Models.DTOs.Common;
namespace CurriculumandCourse_System.Models.DTOs.ComponentType;

public sealed class ComponentTypeQueryParams : PagingQueryParams
{
    public string? Search { get; set; }
    public string? Sort { get; set; }
}
