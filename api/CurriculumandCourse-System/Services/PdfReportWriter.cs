using CurriculumandCourse_System.Models.DTOs.Report;
using System.Globalization;
using PdfSharpCore;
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
        PdfReportDocument report)
    {
        EnsureFontResolver(webRoot);

        var document = new PdfDocument();
        document.Info.Title = report.Title;

        XGraphics? graphics = null;
        PdfPage? page = null;
        var y = 0d;
        const double margin = 32;
        const double footerArea = 42;
        const double cellPadding = 6;
        const double lineHeight = 16;

        var titleFont = new XFont("Sarabun", 16, XFontStyle.Bold);
        var headerFont = new XFont("Sarabun", 11, XFontStyle.Bold);
        var bodyFont = new XFont("Sarabun", 11);
        var sectionFont = new XFont("Sarabun", 11, XFontStyle.Bold);
        var titleBrush = XBrushes.Black;
        var bodyBrush = XBrushes.Black;
        var mutedBrush = XBrushes.Black;
        var tableHeaderBrush = XBrushes.White;
        var tableHeaderTextBrush = XBrushes.Black;
        var sectionBrush = XBrushes.White;
        var alternateRowBrush = XBrushes.White;
        var whiteBrush = XBrushes.White;
        var gridPen = new XPen(XColors.Black, 0.5);
        var titleRulePen = new XPen(XColors.Black, 0.8);
        var columnWidths = Array.Empty<double>();
        var contentWidth = 0d;
        var pageBottom = 0d;

        if (report.Columns.Count == 0)
            throw new ArgumentException("A PDF table must have at least one column.", nameof(report));

        void DrawTableHeader()
        {
            var wrappedHeaders = report.Columns
                .Select((column, index) => WrapText(
                    graphics!,
                    column.Header,
                    headerFont,
                    Math.Max(columnWidths[index] - cellPadding * 2, 24)))
                .ToList();
            var headerLineCount = wrappedHeaders.Max(lines => lines.Count);
            var headerHeight = headerLineCount * lineHeight + cellPadding * 2;
            var x = margin;

            for (var columnIndex = 0; columnIndex < report.Columns.Count; columnIndex++)
            {
                var width = columnWidths[columnIndex];
                var rect = new XRect(x, y, width, headerHeight);
                graphics!.DrawRectangle(gridPen, tableHeaderBrush, rect);

                for (var lineIndex = 0; lineIndex < wrappedHeaders[columnIndex].Count; lineIndex++)
                {
                    graphics.DrawString(
                        wrappedHeaders[columnIndex][lineIndex],
                        headerFont,
                        tableHeaderTextBrush,
                        new XRect(x + cellPadding, y + cellPadding + lineIndex * lineHeight, width - cellPadding * 2, lineHeight),
                        XStringFormats.TopLeft);
                }

                x += width;
            }

            y += headerHeight;
        }

        void NewPage()
        {
            graphics?.Dispose();
            page = document.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = report.Landscape ? PageOrientation.Landscape : PageOrientation.Portrait;
            graphics = XGraphics.FromPdfPage(page);
            contentWidth = page.Width.Point - margin * 2;
            pageBottom = page.Height.Point - margin - footerArea;
            var totalWeight = report.Columns.Sum(column => column.Weight);
            columnWidths = report.Columns
                .Select(column => contentWidth * column.Weight / totalWeight)
                .ToArray();
            y = margin;

            foreach (var line in WrapText(graphics, report.Title, titleFont, contentWidth))
            {
                graphics.DrawString(
                    line,
                    titleFont,
                    titleBrush,
                    new XRect(margin, y, contentWidth, 26),
                    XStringFormats.TopLeft);
                y += 25;
            }

            graphics.DrawLine(
                titleRulePen,
                margin,
                y,
                margin + contentWidth,
                y);
            y += 9;

            foreach (var detail in BuildMetadata(report.Query, report.RecordCount).Concat(report.HeaderDetails))
            {
                foreach (var line in WrapText(graphics, detail, bodyFont, contentWidth))
                {
                    graphics.DrawString(
                        line,
                        bodyFont,
                        mutedBrush,
                        new XRect(margin, y, contentWidth, lineHeight),
                        XStringFormats.TopLeft);
                    y += lineHeight;
                }
            }

            y += 6;
            DrawTableHeader();
        }

        NewPage();

        for (var rowIndex = 0; rowIndex < report.Rows.Count; rowIndex++)
        {
            var row = report.Rows[rowIndex];
            if (row.Cells.Count != report.Columns.Count && !row.IsSection)
            {
                throw new ArgumentException(
                    $"PDF table row {rowIndex + 1} has {row.Cells.Count} cells; expected {report.Columns.Count}.",
                    nameof(report));
            }

            if (row.IsSection)
            {
                var sectionText = string.Join(" | ", row.Cells.Where(cell => !string.IsNullOrWhiteSpace(cell)));
                var sectionLines = WrapText(graphics!, sectionText, sectionFont, contentWidth - cellPadding * 2);
                foreach (var line in sectionLines)
                {
                    if (y + lineHeight + cellPadding * 2 > pageBottom)
                        NewPage();

                    var rect = new XRect(margin, y, contentWidth, lineHeight + cellPadding * 2);
                    graphics!.DrawRectangle(gridPen, sectionBrush, rect);
                    graphics.DrawString(
                        line,
                        sectionFont,
                        titleBrush,
                        new XRect(margin + cellPadding, y + cellPadding, contentWidth - cellPadding * 2, lineHeight),
                        XStringFormats.TopLeft);
                    y += lineHeight + cellPadding * 2;
                }

                continue;
            }

            var cellLines = row.Cells
                .Select((cell, columnIndex) => WrapText(
                    graphics!,
                    cell,
                    bodyFont,
                    Math.Max(columnWidths[columnIndex] - cellPadding * 2, 24)))
                .ToList();
            var totalLines = Math.Max(1, cellLines.Max(lines => lines.Count));
            var lineOffset = 0;

            while (lineOffset < totalLines)
            {
                var availableLines = (int)Math.Floor((pageBottom - y - cellPadding * 2) / lineHeight);
                if (availableLines < 1)
                {
                    NewPage();
                    continue;
                }

                var fragmentLineCount = Math.Min(availableLines, totalLines - lineOffset);
                var rowHeight = fragmentLineCount * lineHeight + cellPadding * 2;
                var background = rowIndex % 2 == 0 ? whiteBrush : alternateRowBrush;
                var x = margin;

                for (var columnIndex = 0; columnIndex < report.Columns.Count; columnIndex++)
                {
                    var width = columnWidths[columnIndex];
                    graphics!.DrawRectangle(
                        gridPen,
                        background,
                        new XRect(x, y, width, rowHeight));

                    for (var lineIndex = 0; lineIndex < fragmentLineCount; lineIndex++)
                    {
                        var sourceLineIndex = lineOffset + lineIndex;
                        if (sourceLineIndex >= cellLines[columnIndex].Count)
                            continue;

                        graphics.DrawString(
                            cellLines[columnIndex][sourceLineIndex],
                            bodyFont,
                            bodyBrush,
                            new XRect(
                                x + cellPadding,
                                y + cellPadding + lineIndex * lineHeight,
                                width - cellPadding * 2,
                                lineHeight),
                            XStringFormats.TopLeft);
                    }

                    x += width;
                }

                y += rowHeight;
                lineOffset += fragmentLineCount;
            }
        }

        graphics?.Dispose();
        graphics = null;

        for (var index = 0; index < document.PageCount; index++)
        {
            var currentPage = document.Pages[index];
            using var footer = XGraphics.FromPdfPage(
                currentPage,
                XGraphicsPdfPageOptions.Append);
            footer.DrawString(
                $"หน้า {index + 1} / {document.PageCount}",
                bodyFont,
                mutedBrush,
                new XRect(margin, currentPage.Height.Point - 40, currentPage.Width.Point - margin * 2, 26),
                XStringFormats.Center);
        }

        using var stream = new MemoryStream();
        document.Save(stream, false);
        return stream.ToArray();
    }

    private static IReadOnlyList<string> WrapText(
        XGraphics graphics,
        string text,
        XFont font,
        double maxWidth)
    {
        var lines = new List<string>();
        var current = string.Empty;
        var paragraphs = text.Replace("\r", string.Empty).Split('\n');
        foreach (var paragraph in paragraphs)
        {
            if (string.IsNullOrWhiteSpace(paragraph))
            {
                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = string.Empty;
                }
                lines.Add(string.Empty);
                continue;
            }

            var words = paragraph.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            foreach (var word in words)
            {
                var candidate = current.Length == 0 ? word : $"{current} {word}";
                if (graphics.MeasureString(candidate, font).Width <= maxWidth)
                {
                    current = candidate;
                    continue;
                }

                if (current.Length > 0)
                {
                    lines.Add(current);
                    current = string.Empty;
                }

                if (graphics.MeasureString(word, font).Width <= maxWidth)
                {
                    current = word;
                }
                else
                {
                    var textElements = StringInfo.GetTextElementEnumerator(word);
                    while (textElements.MoveNext())
                    {
                        var element = textElements.GetTextElement();
                        var elementCandidate = current + element;
                        if (current.Length > 0 && graphics.MeasureString(elementCandidate, font).Width > maxWidth)
                        {
                            lines.Add(current);
                            current = element;
                        }
                        else
                        {
                            current = elementCandidate;
                        }
                    }
                }
            }

            if (current.Length > 0)
            {
                lines.Add(current);
                current = string.Empty;
            }
        }

        return lines.Count == 0 ? [string.Empty] : lines;
    }

    private static IEnumerable<string> BuildMetadata(ReportQueryParams query, int recordCount)
    {
        var filters = new List<string>();
        if (!string.IsNullOrWhiteSpace(query.Search)) filters.Add($"ค้นหา {query.Search}");
        if (!string.IsNullOrWhiteSpace(query.Status)) filters.Add($"สถานะ {query.Status}");
        if (query.CurriculumId.HasValue) filters.Add($"หลักสูตร ID {query.CurriculumId}");
        if (query.MajorId.HasValue) filters.Add($"สาขา ID {query.MajorId}");
        if (query.MajorMasterId.HasValue) filters.Add($"วิชาเอก ID {query.MajorMasterId}");
        if (query.CourseCategoryId.HasValue) filters.Add($"ประเภทรายวิชา ID {query.CourseCategoryId}");
        if (query.Year.HasValue) filters.Add($"พ.ศ. {query.Year}");
        if (!string.IsNullOrWhiteSpace(query.DegreeLevel))
        {
            var degreeLevel = query.DegreeLevel switch
            {
                "BACHELOR" => "ปริญญาตรี",
                "MASTER" => "ปริญญาโท",
                "DOCTORATE" => "ปริญญาเอก",
                _ => query.DegreeLevel
            };
            filters.Add($"ระดับ {degreeLevel}");
        }

        var filterText = filters.Count == 0 ? "ทุกเงื่อนไข" : string.Join(" | ", filters);
        yield return $"จัดทำเมื่อ {DateTimeOffset.Now:dd/MM/yyyy} | จำนวนรายการ {recordCount}";
        yield return $"เงื่อนไขรายงาน: {filterText}";
    }

    private static void EnsureFontResolver(string? webRoot)
    {
        if (_configured)
            return;

        lock (FontSync)
        {
            if (_configured)
                return;

            var regularFontBytes = File.ReadAllBytes(ResolveFontPath(webRoot, "Sarabun-Regular.ttf"));
            var boldFontBytes = File.ReadAllBytes(ResolveFontPath(webRoot, "Sarabun-Bold.ttf"));
            GlobalFontSettings.FontResolver = new SarabunFontResolver(regularFontBytes, boldFontBytes);
            _configured = true;
        }
    }

    private static string ResolveFontPath(string? webRoot, string fileName)
    {
        var candidates = new List<string>
        {
            Path.Combine(AppContext.BaseDirectory, "wwwroot", "fonts", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "fonts", fileName)
        };

        if (!string.IsNullOrWhiteSpace(webRoot))
            candidates.Insert(0, Path.Combine(webRoot, "fonts", fileName));

        var path = candidates.FirstOrDefault(File.Exists);
        if (path is not null)
            return path;

        throw new FileNotFoundException(
            $"Cannot generate PDF because the font file {fileName} was not found. " +
            $"Checked: {string.Join("; ", candidates)}");
    }

    private sealed class SarabunFontResolver(byte[] regularFontBytes, byte[] boldFontBytes) : IFontResolver
    {
        public string DefaultFontName => "Sarabun";

        public byte[] GetFont(string faceName) =>
            faceName == "Sarabun-Bold" ? boldFontBytes : regularFontBytes;

        public FontResolverInfo ResolveTypeface(
            string familyName,
            bool isBold,
            bool isItalic) => new(isBold ? "Sarabun-Bold" : "Sarabun-Regular");
    }
}
