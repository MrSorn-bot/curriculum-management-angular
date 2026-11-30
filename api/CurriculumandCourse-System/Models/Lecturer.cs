using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("Lecturer")]
public class Lecturer
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("lecturer_id")]
    public int LecturerId { get; set; }

    [Column("prefix_th")]
    public string? PrefixTh { get; set; }

    [Column("lecturer_name_th")]
    public string LecturerNameTh { get; set; } = string.Empty;

    [Column("lecturer_name_en")]
    public string? LecturerNameEn { get; set; }

    [Column("position")]
    public string? Position { get; set; }

    [Column("academic_rank")]
    public string? AcademicRank { get; set; }

    [Column("email")]
    public string? Email { get; set; }

    [Column("phone")]
    public string? Phone { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("image_path")]
    public string? ImagePath { get; set; }

    public ICollection<LecturerMajorRole> LecturerMajorRoles { get; set; } = new List<LecturerMajorRole>();
    public ICollection<LecturerQualification> Qualifications { get; set; } = new List<LecturerQualification>();
}
