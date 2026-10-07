namespace CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;

public sealed class CourseCodeRequestQueryParams
{
    private const int MaxPageSize = 100;
    private int _pageSize = 20;

    public string? Search { get; set; }
    public int? CourseId { get; set; }
    public string? Status { get; set; }
    public string Sort { get; set; } = "requestDateDesc";
    public int PageIndex { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
    }
}
