using CurriculumandCourse_System.Models.DTOs.Common;
using System.ComponentModel.DataAnnotations;
namespace CurriculumandCourse_System.Models.DTOs.CourseCategory;
public sealed class CourseCategoryDto { public int CourseCategoryId { get; init; } public int MajorMasterId { get; init; } public string? MajorMasterCode { get; init; } public string MajorMasterNameTh { get; init; } = string.Empty; public string NameTh { get; init; } = string.Empty; public string? NameEn { get; init; } public string? Description { get; init; } public int SortOrder { get; init; } public string Status { get; init; } = string.Empty; }
public sealed class SaveCourseCategoryDto { [Range(1, int.MaxValue)] public int MajorMasterId { get; set; } [Required] public string NameTh { get; set; } = string.Empty; public string? NameEn { get; set; } public string? Description { get; set; } public string Status { get; set; } = "ACTIVE"; }
public sealed class CourseCategoryQueryParams : PagingQueryParams { public int? MajorMasterId { get; set; } public string? Search { get; set; } public string? Status { get; set; } public CourseCategoryQueryParams() => PageSize = 100; }
