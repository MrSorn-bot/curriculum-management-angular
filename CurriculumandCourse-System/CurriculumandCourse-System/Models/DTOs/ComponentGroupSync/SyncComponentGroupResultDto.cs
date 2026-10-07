namespace CurriculumandCourse_System.Models.DTOs.ComponentGroupSync;

public sealed class SyncComponentGroupResultDto
{
    public int CreatedCount { get; set; }
    public int SkippedCount { get; set; }
    public int UpdatedCount { get; set; }
    public List<string> Errors { get; set; } = [];
    public List<string> Messages { get; set; } = [];
}
