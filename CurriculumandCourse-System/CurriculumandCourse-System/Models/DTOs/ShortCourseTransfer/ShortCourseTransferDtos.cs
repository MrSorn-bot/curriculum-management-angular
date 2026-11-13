using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.ShortCourseTransfer;

public sealed class ShortCourseTransferDto
{
    public int ShortCourseTransferId { get; init; }
    public int SourceCourseId { get; init; }
    public string? SourceCourseCode { get; init; }
    public string SourceCourseNameTh { get; init; } = string.Empty;
    public string? SourceCourseNameEn { get; init; }
    public int TargetCourseId { get; init; }
    public string? TargetCourseCode { get; init; }
    public string TargetCourseNameTh { get; init; } = string.Empty;
    public string? TargetCourseNameEn { get; init; }
    public string TargetCourseCategoryNameTh { get; init; } = string.Empty;
    public string TargetCourseMajorMasterNameTh { get; init; } = string.Empty;
    public int TargetCourseCredit { get; init; }
    public int TransferCredits { get; init; }
    public string Status { get; init; } = "ACTIVE";
}

public sealed class ShortCourseTransferSourceSummaryDto
{
    public int SourceCourseId { get; init; }
    public string? SourceCourseCode { get; init; }
    public string SourceCourseNameTh { get; init; } = string.Empty;
    public string? SourceCourseNameEn { get; init; }
    public int? SourceCourseYear { get; init; }
    public string SourceCourseStatus { get; init; } = "ACTIVE";
    public int TransferCourseCount { get; init; }
    public int TotalTransferCredits { get; init; }
    public int ActiveCount { get; init; }
    public int InactiveCount { get; init; }
}

public class CreateShortCourseTransferDto
{
    [Range(1, int.MaxValue)] public int SourceCourseId { get; set; }
    [Range(1, int.MaxValue)] public int TargetCourseId { get; set; }
    [Range(1, int.MaxValue)] public int TransferCredits { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public sealed class UpdateShortCourseTransferDto : CreateShortCourseTransferDto { }

public sealed class BulkCreateShortCourseTransferDto
{
    [Range(1, int.MaxValue)] public int SourceCourseId { get; set; }
    [Required, MinLength(1)] public List<BulkCreateShortCourseTransferItemDto> Items { get; set; } = [];
}

public sealed class BulkCreateShortCourseTransferItemDto
{
    public int TargetCourseId { get; set; }
    public int TransferCredits { get; set; }
    public string? Status { get; set; }
}

public sealed class BulkCreateShortCourseTransferResultDto
{
    public int CreatedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<string> Errors { get; init; } = [];
    public List<string> Messages { get; init; } = [];
}

public sealed class TargetCourseOptionQueryParams
{
    public int? SourceCourseId { get; set; }
    public string? Search { get; set; }
    public bool OnlyNotAdded { get; set; } = true;
}

public sealed class TargetCourseOptionDto
{
    public int CourseId { get; init; }
    public string? CourseCode { get; init; }
    public string CourseNameTh { get; init; } = string.Empty;
    public string? CourseNameEn { get; init; }
    public int Credit { get; init; }
    public bool AlreadyAdded { get; set; }
}

public sealed class ShortCourseTransferQueryParams
{
    public int? SourceCourseId { get; set; }
    public int? TargetCourseId { get; set; }
    public string? Status { get; set; }
    public string? Search { get; set; }
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class ShortCourseTransferSourceQueryParams
{
    public string? Search { get; set; }
    public string? Status { get; set; }
    public string? SortBy { get; set; }
    public string? SortDirection { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
