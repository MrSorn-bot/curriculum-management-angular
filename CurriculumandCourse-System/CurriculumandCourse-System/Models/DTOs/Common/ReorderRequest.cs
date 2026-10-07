using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.Common;

public sealed class ReorderRequest
{
    [Range(1, int.MaxValue)]
    public int NewOrder { get; set; }
}
