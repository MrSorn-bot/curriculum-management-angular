using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("ComponentGroup")]
public class ComponentGroup
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("component_group_id")]
    public int ComponentGroupId { get; set; }

    [Column("major_id")]
    public int MajorId { get; set; }

    [Column("group_type_id")]
    public int GroupTypeId { get; set; }

    [Column("min_credits")]
    public int MinCredits { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [ForeignKey(nameof(MajorId))]
    public Major Major { get; set; } = null!;

    [ForeignKey(nameof(GroupTypeId))]
    public GroupType GroupType { get; set; } = null!;

    public ICollection<ComponentCourse> ComponentCourses { get; set; } = new List<ComponentCourse>();
}
