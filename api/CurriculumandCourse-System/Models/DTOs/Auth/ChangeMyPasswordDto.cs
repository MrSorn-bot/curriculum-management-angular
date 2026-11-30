using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.Auth;

public sealed class ChangeMyPasswordDto
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required]
    [MinLength(6)]
    public string NewPassword { get; set; } = string.Empty;
}
