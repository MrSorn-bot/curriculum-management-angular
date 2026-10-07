using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace CurriculumManagement.Models;

[Table("ComponentCourse")]
[PrimaryKey(nameof(ComponentGroupId), nameof(CourseId))]
public class ComponentCourse
{
    [Column("component_group_id")]
    public int ComponentGroupId { get; set; }

    [Column("course_id")]
    public int CourseId { get; set; }


    [ForeignKey(nameof(ComponentGroupId))]
    public ComponentGroup ComponentGroup { get; set; } = null!;

    [ForeignKey(nameof(CourseId))]
    public Course Course { get; set; } = null!;
}
