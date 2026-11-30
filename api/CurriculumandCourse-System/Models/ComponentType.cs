using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("ComponentType")]
public class ComponentType
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("component_type_id")]
    public int ComponentTypeId { get; set; }

    [Column("component_type_name_th")]
    public string ComponentTypeNameTh { get; set; } = string.Empty;

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [Column("is_copy_allowed")]
    public bool IsCopyAllowed { get; set; }

    [Column("is_free_elective")]
    public bool IsFreeElective { get; set; }

    public ICollection<GroupType> GroupTypes { get; set; } = new List<GroupType>();
}
