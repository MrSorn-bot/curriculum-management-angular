namespace CurriculumandCourse_System.Models.DTOs.Common;

/// <summary>
/// Shared paging for list endpoints. Values are clamped when they are bound, so every service
/// and the <c>pageIndex</c>/<c>pageSize</c> echoed in <see cref="PagedResult{T}"/> see the same
/// numbers. PageSize=1000000 can no longer pull a whole table.
/// </summary>
public abstract class PagingQueryParams
{
    /// <summary>The Vue client loads dropdowns with up to 1000 rows in one call.</summary>
    public const int MaxPageSize = 1000;
    public const int DefaultPageSize = 20;

    private int _pageIndex = 1;
    private int _pageSize = DefaultPageSize;

    public int PageIndex
    {
        get => _pageIndex;
        set => _pageIndex = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? DefaultPageSize : Math.Min(value, MaxPageSize);
    }
}
