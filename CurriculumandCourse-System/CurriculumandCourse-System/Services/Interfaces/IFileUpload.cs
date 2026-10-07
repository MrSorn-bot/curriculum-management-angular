using Microsoft.AspNetCore.Http;

namespace CurriculumandCourse_System.Services.Interfaces;

public interface IFileUpload
{
    Task<string> UploadFileAsync(
        IFormFile file,
        string folder,
        CancellationToken cancellationToken = default);

    bool DeleteFile(string filePath);
}
