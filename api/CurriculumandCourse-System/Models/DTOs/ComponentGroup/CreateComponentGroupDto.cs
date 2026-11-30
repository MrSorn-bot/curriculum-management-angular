using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.ComponentGroup;

public sealed class CreateComponentGroupDto
{
    [Range(1, int.MaxValue)]
    public int MajorId { get; set; }

    [Range(1, int.MaxValue)]
    public int GroupTypeId { get; set; }

    [Range(0, int.MaxValue)]
    public int MinCredits { get; set; }

}
