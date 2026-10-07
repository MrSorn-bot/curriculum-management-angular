namespace CurriculumandCourse_System.Models.DTOs.Report;

public sealed class ReportQueryParams
{
    private const int MaxPageSize = 100;
    private int _pageIndex = 1;
    private int _pageSize = 20;

    public string? Search { get; set; }
    public string? Status { get; set; }

    // MajorId describes curriculum-structure membership; MajorMasterId describes course ownership.
    public int? CurriculumId { get; set; }
    public int? MajorId { get; set; }
    public int? MajorMasterId { get; set; }
    public int? Year { get; set; }

    // Detail filters used by per-system PDF actions.
    public int? CourseId { get; set; }
    public int? CurriculumTransferId { get; set; }
    public int? ShortCourseTransferId { get; set; }
    public int? SourceCourseId { get; set; }
    public int? TargetCourseId { get; set; }

    public string? Sort { get; set; }
    public int PageIndex { get => _pageIndex; set => _pageIndex = Math.Max(1, value); }
    public int PageSize { get => _pageSize; set => _pageSize = Math.Clamp(value, 1, MaxPageSize); }
}

public sealed class CurriculumContextDto
{
    public int CurriculumId { get; init; }
    public string CurriculumCode { get; init; } = string.Empty;
    public string CurriculumNameTh { get; init; } = string.Empty;
    public short CurriculumYear { get; init; }
}
public sealed class MajorReportDto
{
    public int MajorId { get; init; }
    public string MajorNameTh { get; init; } = string.Empty;
    public string? MajorNameEn { get; init; }
    public string Status { get; init; } = string.Empty;
}
public sealed class CurriculumReportDto
{
    public int CurriculumId { get; init; }
    public string CurriculumCode { get; init; } = string.Empty;
    public string CurriculumNameTh { get; init; } = string.Empty;
    public string? CurriculumNameEn { get; init; }
    public short CurriculumYear { get; init; }
    public DateOnly? CouncilApprovalDate { get; init; }
    public string DegreeLevel { get; init; } = string.Empty;
    public string? DegreeNameTh { get; init; }
    public string Status { get; init; } = string.Empty;
    public IReadOnlyList<MajorReportDto> Majors { get; init; } = [];
}
public sealed class CourseReportDto
{
    public int CourseId { get; init; }
    public string? CourseCode { get; init; }
    public string ReportCourseCode { get; init; } = string.Empty;
    public string CourseNameTh { get; init; } = string.Empty;
    public string? CourseNameEn { get; init; }
    public int Credit { get; init; }
    public int LectureHours { get; init; }
    public int PracticeHours { get; init; }
    public byte CourseType { get; init; }
    public int MajorMasterId { get; init; }
    public string MajorMasterNameTh { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public IReadOnlyList<CurriculumContextDto> Curriculums { get; init; } = [];
}
public sealed class ShortCourseReportDto
{
    public int CourseId { get; init; }
    public string? CourseCode { get; init; }
    public string CourseNameTh { get; init; } = string.Empty;
    public string? CourseNameEn { get; init; }
    public string? DescriptionTh { get; init; }
    public int TotalHours { get; init; }
    public int LectureHours { get; init; }
    public int PracticeHours { get; init; }
    public string? ResponsibleMajorNameTh { get; init; }
    public string Status { get; init; } = string.Empty;
}
public sealed class CurriculumTransferReportDto
{
    public int CurriculumTransferId { get; init; }
    public CurriculumContextDto OldCurriculum { get; init; } = null!;
    public CurriculumContextDto NewCurriculum { get; init; } = null!;
    public string? ComparisonFilePaths { get; init; }
    public string Status { get; init; } = string.Empty;
}
public sealed class CreditTransferReportDto
{
    public int ShortCourseTransferId { get; init; }
    public int ShortCourseId { get; init; }
    public string? ShortCourseCode { get; init; }
    public string ShortCourseNameTh { get; init; } = string.Empty;
    public int TargetCourseId { get; init; }
    public string TargetCourseCode { get; init; } = string.Empty;
    public string TargetCourseNameTh { get; init; } = string.Empty;
    public int TransferCredits { get; init; }
    public int TargetCourseCredit { get; init; }
    public CurriculumContextDto? Curriculum { get; init; }
    public MajorReportDto? Major { get; init; }
    public string Status { get; init; } = string.Empty;
}
