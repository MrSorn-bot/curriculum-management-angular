namespace CurriculumandCourse_System.Services;

/// <summary>
/// Maps the "/uploads/..." paths stored in the database to files on disk.
///
/// By default files live in wwwroot/uploads, which a publish can overwrite or delete.
/// Set App:UploadRoot (absolute, or relative to the content root) to keep them in a folder
/// outside the publish output; the URLs stay "/uploads/..." either way.
/// </summary>
public sealed class UploadStorage
{
    public const string RequestPath = "/uploads";

    /// <summary>The folder that holds what is served under <see cref="RequestPath"/>.</summary>
    public string Root { get; }

    /// <summary>True when App:UploadRoot points outside wwwroot.</summary>
    public bool IsExternal { get; }

    public UploadStorage(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configured = configuration["App:UploadRoot"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            Root = Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured.Trim()));
            IsExternal = true;
        }
        else
        {
            var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath)
                ? Path.Combine(environment.ContentRootPath, "wwwroot")
                : environment.WebRootPath;
            Root = Path.GetFullPath(Path.Combine(webRoot, "uploads"));
        }
    }

    /// <summary>
    /// Turns "uploads/a/b" or "/uploads/a/b.pdf" into a physical path under <see cref="Root"/>.
    /// Throws <see cref="ArgumentException"/> for anything outside the uploads area.
    /// </summary>
    public string ToPhysicalPath(string uploadPath)
    {
        var parts = (uploadPath ?? string.Empty)
            .Trim()
            .Replace('\\', '/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0 ||
            !string.Equals(parts[0], "uploads", StringComparison.OrdinalIgnoreCase) ||
            parts.Any(part => part is "." or ".."))
        {
            throw new ArgumentException("ตำแหน่งไฟล์ไม่ถูกต้อง");
        }

        var rootWithSeparator = Root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                + Path.DirectorySeparatorChar;
        var candidate = Path.GetFullPath(Path.Combine([Root, .. parts.Skip(1)]));

        if (!candidate.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(candidate, Root, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ตำแหน่งไฟล์ไม่ถูกต้อง");
        }

        return candidate;
    }
}
