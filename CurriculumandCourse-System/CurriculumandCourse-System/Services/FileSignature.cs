namespace CurriculumandCourse_System.Services;

/// <summary>
/// Checks the first bytes of an upload, so a file renamed to .pdf/.jpg is not accepted on its
/// extension alone. IFormFile.OpenReadStream returns a fresh stream each call, so reading the
/// header here does not affect the later save.
/// </summary>
internal static class FileSignature
{
    private static readonly byte[] Pdf = "%PDF-"u8.ToArray();
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Gif87 = "GIF87a"u8.ToArray();
    private static readonly byte[] Gif89 = "GIF89a"u8.ToArray();
    private static readonly byte[] Riff = "RIFF"u8.ToArray();
    private static readonly byte[] Webp = "WEBP"u8.ToArray();

    /// <summary>The PDF spec allows junk before the header, but it must be in the first 1024 bytes.</summary>
    public static bool IsPdf(IFormFile file)
    {
        var header = ReadHeader(file, 1024);
        return header.AsSpan().IndexOf(Pdf) >= 0;
    }

    /// <summary>True when the content matches the image type its extension claims.</summary>
    public static bool IsImage(IFormFile file, string extension)
    {
        var header = ReadHeader(file, 16).AsSpan();
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => header.StartsWith(Jpeg),
            ".png" => header.StartsWith(Png),
            ".gif" => header.StartsWith(Gif87) || header.StartsWith(Gif89),
            ".webp" => header.StartsWith(Riff) && header.Length >= 12 && header[8..12].SequenceEqual(Webp),
            _ => false
        };
    }

    private static byte[] ReadHeader(IFormFile file, int maxBytes)
    {
        using var stream = file.OpenReadStream();
        var buffer = new byte[Math.Min(maxBytes, file.Length)];
        var read = 0;
        while (read < buffer.Length)
        {
            var n = stream.Read(buffer, read, buffer.Length - read);
            if (n == 0) break;
            read += n;
        }
        return read == buffer.Length ? buffer : buffer[..read];
    }
}
