namespace CurriculumandCourse_System.Models.DTOs.Curriculum;

public sealed class CurriculumQueryParams
{
    private const int MaxPageSize = 100;
    private int _pageSize = 20;

    public string? Search { get; set; }
    public short? Year { get; set; }
    public string? DegreeLevel { get; set; }
    public string? Status { get; set; }
    public string Sort { get; set; } = "yearDesc";
    public int PageIndex { get; set; } = 1;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
    }
}
