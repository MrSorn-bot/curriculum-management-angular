using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.Auth;

public sealed class UpdateMyProfileDto
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(200)]
    public string? FullName { get; set; }

    [StringLength(50)]
    public string? PhoneNumber { get; set; }
}
