using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.GroupType;

public class UpdateGroupTypeDto
{
    public int ComponentTypeId { get; set; }

    public string GroupTypeNameTh { get; set; } = string.Empty;

    public bool IsCopyAllowed { get; set; }
    public bool IsCore { get; set; }
}
