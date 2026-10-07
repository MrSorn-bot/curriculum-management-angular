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
    public string Status { get; init; } = "ACTIVE";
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
