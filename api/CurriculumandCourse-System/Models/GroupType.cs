using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("GroupType")]
public class GroupType
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("group_type_id")]
    public int GroupTypeId { get; set; }

    [Column("group_type_name_th")]
    public string GroupTypeNameTh { get; set; } = string.Empty;

    [Column("component_type_id")]
    public int ComponentTypeId { get; set; }
    public ComponentType? ComponentType { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [Column("is_copy_allowed")]
    public bool IsCopyAllowed { get; set; }

    [Column("is_core")]
    public bool IsCore { get; set; }

    public ICollection<ComponentGroup> ComponentGroups { get; set; } = new List<ComponentGroup>();
}
