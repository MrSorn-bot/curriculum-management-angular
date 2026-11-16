namespace CurriculumandCourse_System.Services;

internal static class DocumentFileHelper
{
    public const char Separator = '|';
    public const long MaxPdfFileSize = 50L * 1024L * 1024L;

    public static IReadOnlyList<string> Split(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Array.Empty<string>();

        return value
            .Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static string? Join(IEnumerable<string> paths)
    {
        var values = paths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Select(path => path.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return values.Length == 0 ? null : string.Join(Separator, values);
    }

    public static void ValidatePdfFiles(IReadOnlyCollection<IFormFile> files)
    {
        if (files.Count == 0)
            throw new ArgumentException("กรุณาเลือกไฟล์ PDF อย่างน้อย 1 ไฟล์");

        foreach (var file in files)
        {
            if (file is null || file.Length == 0)
                throw new ArgumentException("ไฟล์ที่อัปโหลดต้องไม่เป็นไฟล์ว่าง");

            if (file.Length > MaxPdfFileSize)
                throw new ArgumentException("ไฟล์ PDF แต่ละไฟล์ต้องมีขนาดไม่เกิน 50 MB");

            if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("รองรับเฉพาะไฟล์ PDF เท่านั้น");

            if (!FileSignature.IsPdf(file))
                throw new ArgumentException("ไฟล์นี้ไม่ใช่ PDF ที่ถูกต้อง (นามสกุล .pdf แต่เนื้อหาไม่ใช่ PDF)");
        }
    }
}
