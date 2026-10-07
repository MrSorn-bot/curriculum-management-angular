using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.ComponentType;

public sealed class UpdateComponentTypeDto
{
    [Required]
    public string ComponentTypeNameTh { get; set; } = string.Empty;

    public bool IsCopyAllowed { get; set; }
    public bool IsFreeElective { get; set; }
}
