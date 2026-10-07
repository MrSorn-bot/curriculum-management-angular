namespace CurriculumandCourse_System.Models.DTOs.ComponentGroupSync;

public sealed class SyncComponentGroupPreviewDto
{
    public int ComponentTypeId { get; set; }
    public string ComponentTypeNameTh { get; set; } = string.Empty;
    public List<SyncGroupTypeDto> GroupTypes { get; set; } = [];
    public List<SyncCurriculumDto> Curriculums { get; set; } = [];
}

public sealed class SyncGroupTypeDto
{
    public int GroupTypeId { get; set; }
    public string GroupTypeNameTh { get; set; } = string.Empty;
    public int ComponentTypeId { get; set; }
    public int SortOrder { get; set; }
}

public sealed class SyncCurriculumDto
{
    public int CurriculumId { get; set; }
    public string CurriculumCode { get; set; } = string.Empty;
    public string CurriculumNameTh { get; set; } = string.Empty;
    public List<SyncMajorDto> Majors { get; set; } = [];
}

public sealed class SyncMajorDto
{
    public int MajorId { get; set; }
    public string MajorNameTh { get; set; } = string.Empty;
    public int CurriculumId { get; set; }
}
