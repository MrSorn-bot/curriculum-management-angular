namespace CurriculumandCourse_System.Models.DTOs.ComponentGroupSync;

public sealed class SyncComponentGroupRequestDto
{
    public List<int> MajorIds { get; set; } = [];
    public List<SyncSelectedGroupTypeDto> GroupTypes { get; set; } = [];
    public bool OverwriteExisting { get; set; }
}

public sealed class SyncSelectedGroupTypeDto
{
    public int GroupTypeId { get; set; }
    public int MinCredits { get; set; }
}

public sealed class SyncSelectedGroupsRequestDto
{
    public int CurriculumId { get; set; }
    public List<int> MajorIds { get; set; } = [];
    public List<SyncSelectedGroupTypeDto> Items { get; set; } = [];
    public bool OverwriteExisting { get; set; }
}
