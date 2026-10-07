using System.ComponentModel.DataAnnotations;

namespace CurriculumandCourse_System.Models.DTOs.ComponentCourse;

public sealed class CreateComponentCourseDto
{
    [Range(1, int.MaxValue)]
    public int ComponentGroupId { get; set; }

    [Range(1, int.MaxValue)]
    public int CourseId { get; set; }

}
