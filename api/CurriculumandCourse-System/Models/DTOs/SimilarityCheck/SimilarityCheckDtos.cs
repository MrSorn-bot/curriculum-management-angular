namespace CurriculumandCourse_System.Models.DTOs.SimilarityCheck;

public sealed class CourseSimilarityCheckRequestDto
{
    public int? EntityId { get; set; }
    public string? Code { get; set; }
    public string? NameTh { get; set; }
    public string? NameEn { get; set; }
    public string? DescriptionTh { get; set; }
    public string? DescriptionEn { get; set; }
    public int? CourseYear { get; set; }
}

public sealed class CurriculumSimilarityCheckRequestDto
{
    public int? EntityId { get; set; }
    public string? Code { get; set; }
    public string? NameTh { get; set; }
    public string? NameEn { get; set; }
    public short? CurriculumYear { get; set; }
}

public sealed class MajorSimilarityCheckRequestDto
{
    public int? EntityId { get; set; }
    public int? CurriculumId { get; set; }
    public string? NameTh { get; set; }
    public string? NameEn { get; set; }
    public string? Description { get; set; }
    public short? CurriculumYear { get; set; }
}

public sealed class SimilarityCheckResultDto
{
    public int EntityId { get; init; }
    public string? Code { get; init; }
    public string NameTh { get; init; } = string.Empty;
    public string? NameEn { get; init; }
    public int? Year { get; init; }
    public string MatchType { get; init; } = "SIMILAR";
    public bool CodeMatch { get; init; }
    public int CodeSimilarity { get; init; }
    public int NameSimilarity { get; init; }
    public int? DescriptionSimilarity { get; init; }
    public string? ContextCode { get; init; }
    public string? ContextName { get; init; }
}
