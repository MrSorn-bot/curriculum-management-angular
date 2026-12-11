using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace CurriculumManagement.Models;

[Table("Curriculum")]
[Index(nameof(CurriculumCode), nameof(CurriculumYear), IsUnique = true)]
public class Curriculum
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("curriculum_id")]
    public int CurriculumId { get; set; }

    [Column("curriculum_code")]
    public string CurriculumCode { get; set; } = string.Empty;

    [Column("curriculum_name_th")]
    public string CurriculumNameTh { get; set; } = string.Empty;

    [Column("curriculum_name_en")]
    public string? CurriculumNameEn { get; set; }

    [Column("curriculum_year")]
    public short CurriculumYear { get; set; }

    /// <summary>NEW (หลักสูตรใหม่) or REVISED (หลักสูตรปรับปรุง).</summary>
    [Required]
    [MaxLength(20)]
    [Column("curriculum_type")]
    public string CurriculumType { get; set; } = "NEW";

    [Column("start_academic_year")]
    public short StartAcademicYear { get; set; }

    [Column("council_approval_date", TypeName = "date")]
    public DateOnly? CouncilApprovalDate { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("degree_level")]
    public string DegreeLevel { get; set; } = "BACHELOR";

    [Column("degree_name_th")]
    public string? DegreeNameTh { get; set; }

    [Column("degree_name_en")]
    public string? DegreeNameEn { get; set; }

    [Column("degree_abbr_th")]
    public string? DegreeAbbrTh { get; set; }

    [Column("degree_abbr_en")]
    public string? DegreeAbbrEn { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("description", TypeName = "nvarchar(max)")]
    public string? Description { get; set; }

    // มคอ.2 is one book for the whole curriculum; multiple stored paths are separated with |.
    [Column("tqf2_file_paths", TypeName = "nvarchar(max)")]
    public string? Tqf2FilePaths { get; set; }

    public ICollection<Major> Majors { get; set; } = new List<Major>();
}
