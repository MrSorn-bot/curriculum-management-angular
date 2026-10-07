namespace CurriculumandCourse_System.Models.DTOs.Major;

public sealed class MajorQueryParams
{
    private const int MaxPageSize = 100;
    private int _pageSize = 20;

    public string? Search { get; set; }
    public int? CurriculumId { get; set; }
    public int? MajorMasterId { get; set; }
    public string? Status { get; set; }
    public string Sort { get; set; } = "orderAsc";
    public int PageIndex { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
    }
}
