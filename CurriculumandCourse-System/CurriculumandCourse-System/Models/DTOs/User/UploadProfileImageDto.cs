using Microsoft.AspNetCore.Http;

namespace CurriculumandCourse_System.Models.DTOs.User;

public sealed class UploadProfileImageDto
{
    public IFormFile? Image { get; set; }
}
