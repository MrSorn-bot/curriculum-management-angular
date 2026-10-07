using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("LecturerQualification")]
public class LecturerQualification
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("qualification_id")]
    public int QualificationId { get; set; }

    [Column("lecturer_id")]
    public int LecturerId { get; set; }

    [Column("degree_level")]
    public string DegreeLevel { get; set; } = string.Empty;

    [Column("degree_name_th")]
    public string DegreeNameTh { get; set; } = string.Empty;

    [Column("degree_name_en")]
    public string? DegreeNameEn { get; set; }

    [Column("major_field_th")]
    public string? MajorFieldTh { get; set; }

    [Column("major_field_en")]
    public string? MajorFieldEn { get; set; }

    [Column("university_name_th")]
    public string? UniversityNameTh { get; set; }

    [Column("university_name_en")]
    public string? UniversityNameEn { get; set; }

    [Column("graduation_year")]
    public short GraduationYear { get; set; }

    [Column("remark", TypeName = "nvarchar(max)")]
    public string? Remark { get; set; }

    [ForeignKey(nameof(LecturerId))]
    public Lecturer Lecturer { get; set; } = null!;
}
