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
}
