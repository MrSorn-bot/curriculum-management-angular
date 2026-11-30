using CurriculumandCourse_System.Services.Interfaces;

namespace CurriculumandCourse_System.Services;

public sealed class FileUpload : IFileUpload
{
    private readonly UploadStorage _storage;

    public FileUpload(UploadStorage storage)
    {
        _storage = storage;
    }

    public async Task<string> UploadFileAsync(
        IFormFile file,
        string folder,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException("ไฟล์ที่อัปโหลดต้องไม่เป็นไฟล์ว่าง");

        var normalizedFolder = NormalizeFolder(folder);
        var folderPath = _storage.ToPhysicalPath(normalizedFolder);
        Directory.CreateDirectory(folderPath);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var originalBaseName = SanitizeFileName(Path.GetFileNameWithoutExtension(file.FileName));
        var fileName = $"{Guid.NewGuid():N}_{originalBaseName}{extension}";
        var fullPath = Path.Combine(folderPath, fileName);

        await using var stream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);

        return $"/{normalizedFolder}/{fileName}";
    }

    public bool DeleteFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        string fullPath;
        try
        {
            fullPath = _storage.ToPhysicalPath(filePath);
        }
        catch (ArgumentException)
        {
            // Only files under /uploads can ever be deleted through here.
            return false;
        }

        if (!File.Exists(fullPath))
            return false;

        File.Delete(fullPath);
        return true;
    }

    private static string NormalizeFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("Upload folder is required.");

        var normalized = folder
            .Trim()
            .Replace('\\', '/')
            .Trim('/');

        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || parts.Any(part => part is "." or ".."))
            throw new ArgumentException("Invalid upload folder.");

        // URL form ("uploads/a/b"); UploadStorage maps it to disk.
        return string.Join('/', parts);
    }

    private static string SanitizeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sanitized = new string(value
            .Where(character => !invalid.Contains(character))
            .ToArray())
            .Trim();

        if (string.IsNullOrWhiteSpace(sanitized))
            sanitized = "document";

        return sanitized.Length <= 80 ? sanitized : sanitized[..80];
    }
}
