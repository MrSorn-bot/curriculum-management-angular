using CurriculumandCourse_System.Services.Interfaces;

namespace CurriculumandCourse_System.Services;

public sealed class FileUpload : IFileUpload
{
    private readonly IWebHostEnvironment _environment;

    public FileUpload(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<string> UploadFileAsync(
        IFormFile file,
        string folder,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            throw new ArgumentException("File is empty.");

        var normalizedFolder = NormalizeFolder(folder);
        var webRoot = GetWebRoot();
        var folderPath = SafeCombine(webRoot, normalizedFolder);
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

        return $"/{normalizedFolder.Replace('\\', '/')}/{fileName}";
    }

    public bool DeleteFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return false;

        var relativePath = filePath.Trim().TrimStart('/', '\\');
        if (relativePath.Length == 0)
            return false;

        var webRoot = GetWebRoot();
        var fullPath = SafeCombine(webRoot, relativePath);

        if (!File.Exists(fullPath))
            return false;

        File.Delete(fullPath);
        return true;
    }

    private string GetWebRoot()
    {
        var webRoot = string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? Path.Combine(_environment.ContentRootPath, "wwwroot")
            : _environment.WebRootPath;

        Directory.CreateDirectory(webRoot);
        return Path.GetFullPath(webRoot);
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

        return string.Join(Path.DirectorySeparatorChar, parts);
    }

    private static string SafeCombine(string root, string relativePath)
    {
        var rootFullPath = Path.GetFullPath(root)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        var candidate = Path.GetFullPath(Path.Combine(rootFullPath, relativePath));
        if (!candidate.StartsWith(rootFullPath, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Invalid file path.");

        return candidate;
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
