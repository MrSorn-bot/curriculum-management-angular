namespace CurriculumandCourse_System.Models.DTOs.ComponentGroupCopy;

public sealed class StructureCopyPreviewDto { public int TargetMajorId { get; set; } public string TargetMajorNameTh { get; set; } = string.Empty; public int CurriculumId { get; set; } public List<StructureCopySourceDto> Sources { get; set; } = []; }
public sealed class StructureCopySourceDto { public int MajorId { get; set; } public string MajorNameTh { get; set; } = string.Empty; public int GroupCount { get; set; } public int CourseCount { get; set; } public List<CopyCandidateDto> Groups { get; set; } = []; }
public sealed class CopyCandidateDto {
    public int ComponentGroupId { get; set; }
    public int ComponentTypeId { get; set; }
    public string ComponentTypeNameTh { get; set; } = string.Empty;
    public int GroupTypeId { get; set; }
    public string GroupTypeNameTh { get; set; } = string.Empty;
    public bool IsCore { get; set; }
    public bool IsCopyAllowed { get; set; }
    public bool EffectiveCopyAllowed { get; set; }
    public int CourseCount { get; set; }
    public int MinCredits { get; set; }
    public bool AlreadyExistsInTarget { get; set; }
    public int TargetCourseCount { get; set; }
    /// <summary>Courses not yet anywhere in the target major, so they will be linked.</summary>
    public int NewCourseCount { get; set; }
    /// <summary>Courses already in the target major (any group), so they will be skipped.</summary>
    public int DuplicateCourseCount { get; set; }
    public List<CopyCourseDto> Courses { get; set; } = [];
}
public sealed class CopyCourseDto {
    public int CourseId { get; set; }
    public string? CourseCode { get; set; }
    public string CourseNameTh { get; set; } = string.Empty;
    public int Credit { get; set; }
    /// <summary>Target-major group that already holds this course; null when the course is new to the major.</summary>
    public string? ExistingGroupTypeNameTh { get; set; }
}
public sealed class CopyStructureRequestDto {
    public int SourceMajorId { get; set; }
    public int TargetMajorId { get; set; }
    public int GroupTypeId { get; set; }
    public int? ComponentTypeId { get; set; }
}
public sealed class CopyStructureResultDto {
    public int CreatedGroupCount { get; set; }
    public int CreatedCourseRelationCount { get; set; }
    public int SkippedDuplicateCourseCount { get; set; }
    public string Message { get; set; } = string.Empty;
}
