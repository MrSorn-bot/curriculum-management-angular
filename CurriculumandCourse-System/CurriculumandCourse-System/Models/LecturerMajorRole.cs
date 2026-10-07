using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("LecturerMajorRole")]
public class LecturerMajorRole
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("lecturer_major_role_id")]
    public int LecturerMajorRoleId { get; set; }

    [Column("lecturer_id")]
    public int LecturerId { get; set; }

    [Column("major_id")]
    public int MajorId { get; set; }

    [Column("role_type")]
    public string RoleType { get; set; } = string.Empty;

    [Column("start_date", TypeName = "date")]
    public DateOnly StartDate { get; set; }

    [Column("remark", TypeName = "nvarchar(max)")]
    public string? Remark { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [ForeignKey(nameof(LecturerId))]
    public Lecturer Lecturer { get; set; } = null!;

    [ForeignKey(nameof(MajorId))]
    public Major Major { get; set; } = null!;
}
