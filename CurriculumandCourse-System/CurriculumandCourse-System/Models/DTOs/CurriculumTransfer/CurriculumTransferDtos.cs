using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.CurriculumTransfer;

public sealed class CurriculumTransferDto
{
    public int CurriculumTransferId { get; init; }
    public int OldCurriculumId { get; init; }
    public string OldCurriculumCode { get; init; } = string.Empty;
    public string OldCurriculumNameTh { get; init; } = string.Empty;
    public short OldCurriculumYear { get; init; }
    public int NewCurriculumId { get; init; }
    public string NewCurriculumCode { get; init; } = string.Empty;
    public string NewCurriculumNameTh { get; init; } = string.Empty;
    public short NewCurriculumYear { get; init; }
    public string? ComparisonFilePaths { get; init; }
    public int CoursePairCount { get; init; }
    public string Status { get; init; } = "ACTIVE";
}

public sealed class CurriculumTransferCourseDto
{
    public int CurriculumTransferCourseId { get; init; }
    public int CurriculumTransferId { get; init; }
    public int OldCourseId { get; init; }
    public string? OldCourseCode { get; init; }
    public string OldCourseNameTh { get; init; } = string.Empty;
    public string? OldCourseNameEn { get; init; }
    public int OldCourseCredit { get; init; }
    public int NewCourseId { get; init; }
    public string? NewCourseCode { get; init; }
    public string NewCourseNameTh { get; init; } = string.Empty;
    public string? NewCourseNameEn { get; init; }
    public int NewCourseCredit { get; init; }
    public string? Note { get; init; }
}

public sealed class CreateCurriculumTransferCourseDto
{
    [Range(1, int.MaxValue)] public int OldCourseId { get; set; }
    [Range(1, int.MaxValue)] public int NewCourseId { get; set; }
    [MaxLength(500)] public string? Note { get; set; }
}

public sealed class CurriculumCourseOptionDto
{
    public int CourseId { get; init; }
    public string? CourseCode { get; init; }
    public string CourseNameTh { get; init; } = string.Empty;
    public string? CourseNameEn { get; init; }
    public int Credit { get; init; }
}

public sealed class CurriculumTransferCourseOptionsDto
{
    public IReadOnlyList<CurriculumCourseOptionDto> OldCourses { get; init; } = [];
    public IReadOnlyList<CurriculumCourseOptionDto> NewCourses { get; init; } = [];
}

public class CreateCurriculumTransferDto
{
    [Range(1, int.MaxValue)] public int OldCurriculumId { get; set; }
    [Range(1, int.MaxValue)] public int NewCurriculumId { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public sealed class UpdateCurriculumTransferDto : CreateCurriculumTransferDto { }

public sealed class CurriculumTransferQueryParams
{
    public int? OldCurriculumId { get; set; }
    public int? NewCurriculumId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? Sort { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
