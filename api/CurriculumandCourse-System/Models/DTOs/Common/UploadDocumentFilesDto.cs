namespace CurriculumandCourse_System.Models.DTOs.Common;

public sealed class UploadDocumentFilesDto
{
    public List<IFormFile> Files { get; set; } = [];
}
