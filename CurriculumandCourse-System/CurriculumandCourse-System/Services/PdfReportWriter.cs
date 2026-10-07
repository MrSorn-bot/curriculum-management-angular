using CurriculumandCourse_System.Models.DTOs.Report;
using PdfSharpCore.Drawing;
using PdfSharpCore.Fonts;
using PdfSharpCore.Pdf;

namespace CurriculumandCourse_System.Services;

internal static class PdfReportWriter
{
    private static readonly object FontSync = new();
    private static bool _configured;

    public static byte[] Create(
        string? webRoot,
        string title,
        ReportQueryParams query,
        IReadOnlyList<string> rows)
    {
        EnsureFontResolver(webRoot);

        var document = new PdfDocument();
        document.Info.Title = title;

        XGraphics? graphics = null;
        PdfPage? page = null;
        var y = 0d;

        var heading = new XFont("Sarabun", 16);
        var regular = new XFont("Sarabun", 9);

        void NewPage()
        {
            graphics?.Dispose();
            page = document.AddPage();
            graphics = XGraphics.FromPdfPage(page);
            y = 42;

            graphics.DrawString(
                title,
                heading,
                XBrushes.Black,
                new XRect(40, y, page.Width - 80, 25));
            y += 25;

            graphics.DrawString(
                $"Generated: {DateTimeOffset.Now:yyyy-MM-dd HH:mm} | " +
                $"Filters: search={query.Search ?? "-"}, status={query.Status ?? "-"} | " +
                $"Records: {rows.Count}",
                regular,
                XBrushes.Black,
                new XRect(40, y, page.Width - 80, 18));
            y += 24;
        }

        NewPage();

        foreach (var row in rows)
        {
            if (y > page!.Height - 45)
                NewPage();

            graphics!.DrawString(
                row,
                regular,
                XBrushes.Black,
                new XRect(40, y, page!.Width - 80, 22),
                XStringFormats.TopLeft);
            y += 22;
        }

        for (var index = 0; index < document.PageCount; index++)
        {
            var currentPage = document.Pages[index];
            using var footer = XGraphics.FromPdfPage(
                currentPage,
                XGraphicsPdfPageOptions.Append);
            footer.DrawString(
                $"Page {index + 1} of {document.PageCount}",
                regular,
                XBrushes.Black,
                new XRect(40, currentPage.Height - 28, currentPage.Width - 80, 15),
                XStringFormats.Center);
        }

        graphics?.Dispose();
        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }

    private static void EnsureFontResolver(string? webRoot)
    {
        if (_configured)
            return;

        lock (FontSync)
        {
            if (_configured)
                return;

            var fontPath = ResolveFontPath(webRoot);
            var fontBytes = File.ReadAllBytes(fontPath);
            GlobalFontSettings.FontResolver = new SarabunFontResolver(fontBytes);
            _configured = true;
        }
    }

    private static string ResolveFontPath(string? webRoot)
    {
        var candidates = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "wwwroot", "fonts", "Sarabun-Regular.ttf"),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "fonts", "Sarabun-Regular.ttf")
        };

        if (!string.IsNullOrWhiteSpace(webRoot))
            candidates.Insert(0, Path.Combine(webRoot, "fonts", "Sarabun-Regular.ttf"));

        var path = candidates.FirstOrDefault(File.Exists);
        if (path is not null)
            return path;

        throw new FileNotFoundException(
            "Cannot generate PDF because the Thai font file Sarabun-Regular.ttf was not found. " +
            $"Checked: {string.Join("; ", candidates)}");
    }

    private sealed class SarabunFontResolver(byte[] fontBytes) : IFontResolver
    {
        public string DefaultFontName => "Sarabun";

        public byte[] GetFont(string faceName) => fontBytes;

        public FontResolverInfo ResolveTypeface(
            string familyName,
            bool isBold,
            bool isItalic) => new("Sarabun-Regular");
    }
}
