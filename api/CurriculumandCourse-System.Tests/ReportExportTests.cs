using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.Report;
using CurriculumandCourse_System.Services;

namespace CurriculumandCourse_System.Tests;

/// <summary>A2: PDF export must always terminate.</summary>
public class ReportExportTests
{
    private static Func<ReportQueryParams, CancellationToken, Task<PagedResult<int>>> Pages(
        int totalCount, Func<int, int> rowsOnPage)
    {
        return (q, _) =>
        {
            var rows = rowsOnPage(q.PageIndex);
            return Task.FromResult(new PagedResult<int>
            {
                PageIndex = q.PageIndex,
                PageSize = q.PageSize,
                TotalCount = totalCount,
                Data = Enumerable.Range(0, rows).ToList()
            });
        };
    }

    [Fact]
    public async Task Collects_every_page()
    {
        var rows = await ReportService.CollectAllPagesAsync(
            new ReportQueryParams(),
            Pages(totalCount: 250, rowsOnPage: page => page <= 2 ? 100 : 50),
            CancellationToken.None);

        Assert.Equal(250, rows.Count);
    }

    [Fact]
    public async Task Stops_when_a_page_comes_back_empty_even_if_count_says_more()
    {
        // Rows were deleted during export: the count still says 300, but page 2 is empty.
        var calls = 0;
        var fetch = Pages(totalCount: 300, rowsOnPage: page => page == 1 ? 100 : 0);

        var rows = await ReportService.CollectAllPagesAsync(
            new ReportQueryParams(),
            (q, ct) => { calls++; return fetch(q, ct); },
            CancellationToken.None);

        Assert.Equal(100, rows.Count);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task Never_reads_more_than_the_page_limit_when_count_keeps_growing()
    {
        // Pathological source: every page is full and the count is always ahead.
        // It must end either way: by returning or by rejecting the oversized export.
        var calls = 0;
        try
        {
            var rows = await ReportService.CollectAllPagesAsync(
                new ReportQueryParams(),
                (q, _) =>
                {
                    calls++;
                    return Task.FromResult(new PagedResult<int>
                    {
                        PageIndex = q.PageIndex,
                        PageSize = q.PageSize,
                        TotalCount = q.PageIndex * q.PageSize + 1,
                        Data = Enumerable.Range(0, q.PageSize).ToList()
                    });
                },
                CancellationToken.None);

            Assert.True(rows.Count <= ReportService.MaxExportRows);
        }
        catch (ArgumentException)
        {
            // Rejected once the count passed the limit.
        }

        Assert.True(calls <= ReportService.MaxExportRows / 100 + 1);
    }

    [Fact]
    public async Task Rejects_exports_above_the_row_limit_with_a_Thai_message()
    {
        var error = await Assert.ThrowsAsync<ArgumentException>(() => ReportService.CollectAllPagesAsync(
            new ReportQueryParams(),
            Pages(totalCount: ReportService.MaxExportRows + 1, rowsOnPage: _ => 100),
            CancellationToken.None));

        Assert.Contains("กรุณากรองข้อมูลให้แคบลง", error.Message);
    }

    [Fact]
    public void Curriculum_name_cell_lists_all_Thai_lines_before_the_English_ones()
    {
        var cell = ReportService.CurriculumNameCell(new CurriculumReportDto
        {
            CurriculumNameTh = "หลักสูตรวิทยาศาสตรบัณฑิต (หลักสูตรปรับปรุง พ.ศ. 2569)",
            CurriculumNameEn = "Bachelor of Science Program (Revised 2026)",
            DegreeNameTh = "วิทยาศาสตรบัณฑิต",
            DegreeAbbrTh = "วท.บ.",
            DegreeNameEn = "Bachelor of Science",
            DegreeAbbrEn = "B.Sc."
        });

        Assert.Equal(
            "หลักสูตรวิทยาศาสตรบัณฑิต (หลักสูตรปรับปรุง พ.ศ. 2569)\n" +
            "ปริญญา วิทยาศาสตรบัณฑิต (วท.บ.)\n" +
            "Bachelor of Science Program (Revised 2026)\n" +
            "Bachelor of Science (B.Sc.)",
            cell);
    }

    [Fact]
    public void Curriculum_name_cell_leaves_out_missing_English_parts()
    {
        var cell = ReportService.CurriculumNameCell(new CurriculumReportDto
        {
            CurriculumNameTh = "หลักสูตรครุศาสตรบัณฑิต",
            DegreeNameTh = "ครุศาสตรบัณฑิต"
        });

        Assert.Equal("หลักสูตรครุศาสตรบัณฑิต\nปริญญา ครุศาสตรบัณฑิต", cell);
    }

    [Theory]
    [InlineData("NEW", "หลักสูตรใหม่")]
    [InlineData("REVISED", "หลักสูตรปรับปรุง")]
    public void Curriculum_type_has_a_Thai_label(string type, string label) =>
        Assert.Equal(label, ReportService.CurriculumTypeLabel(type));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Pdf_pages_follow_the_report_orientation(bool landscape)
    {
        var report = new PdfReportDocument(
            "รายงานหลักสูตร",
            new ReportQueryParams(),
            ["จำนวนหลักสูตร 1 รายการ"],
            [new("ลำดับ", 0.5), new("หลักสูตร", 2.0)],
            [new PdfReportRow(["1", "หลักสูตรทดสอบ"])],
            1,
            landscape);

        var bytes = PdfReportWriter.Create(FindWebRoot(), report);

        using var document = PdfSharpCore.Pdf.IO.PdfReader.Open(
            new MemoryStream(bytes),
            PdfSharpCore.Pdf.IO.PdfDocumentOpenMode.Import);
        var page = document.Pages[0];
        // A viewer shows the media box turned by /Rotate, so measure the page as it is displayed.
        var box = page.MediaBox;
        var turned = page.Elements.GetInteger("/Rotate") % 180 != 0;
        var shownWidth = turned ? box.Height : box.Width;
        var shownHeight = turned ? box.Width : box.Height;

        Assert.Equal(landscape, shownWidth > shownHeight);
    }

    /// <summary>The API project's wwwroot (it holds the PDF fonts), found from this source file.</summary>
    private static string FindWebRoot([System.Runtime.CompilerServices.CallerFilePath] string sourceFile = "") =>
        Path.GetFullPath(Path.Combine(
            Path.GetDirectoryName(sourceFile)!, "..", "CurriculumandCourse-System", "wwwroot"));
}
