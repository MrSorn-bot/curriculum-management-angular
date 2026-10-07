using System.ComponentModel.DataAnnotations;
namespace CurriculumandCourse_System.Models.DTOs.MajorMaster;
public sealed class MajorMasterDto { public int MajorMasterId { get; init; } public string NameTh { get; init; } = string.Empty; public string? NameEn { get; init; } public string? Description { get; init; } public string Status { get; init; } = string.Empty; }
public sealed class SaveMajorMasterDto { [Required] public string NameTh { get; set; } = string.Empty; public string? NameEn { get; set; } public string? Description { get; set; } public string Status { get; set; } = "ACTIVE"; }
public sealed class MajorMasterQueryParams { public string? Search { get; set; } public string? Status { get; set; } public int PageIndex { get; set; } = 1; public int PageSize { get; set; } = 20; }
