using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("Major")]
public class Major
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("major_id")]
    public int MajorId { get; set; }

    [Column("curriculum_id")]
    public int CurriculumId { get; set; }

    [Column("major_master_id")]
    public int MajorMasterId { get; set; }

    [MaxLength(30)]
    [Column("major_code")]
    public string MajorCode { get; set; } = string.Empty;

    [Column("major_name_th")]
    public string MajorNameTh { get; set; } = string.Empty;

    [Column("major_name_en")]
    public string? MajorNameEn { get; set; }

    [Column("description", TypeName = "nvarchar(max)")]
    public string? Description { get; set; }

    // Multiple stored paths are separated with | to keep the schema simple.
    [Column("career_file_paths", TypeName = "nvarchar(max)")]
    public string? CareerFilePaths { get; set; }

    [Column("tqf2_file_paths", TypeName = "nvarchar(max)")]
    public string? Tqf2FilePaths { get; set; }

    [Column("min_total_credits")]
    public int MinTotalCredits { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("sort_order")]
    public int SortOrder { get; set; }

    [ForeignKey(nameof(CurriculumId))]
    public Curriculum Curriculum { get; set; } = null!;
    public MajorMaster MajorMaster { get; set; } = null!;

    public ICollection<ComponentGroup> ComponentGroups { get; set; } = new List<ComponentGroup>();
    public ICollection<LecturerMajorRole> LecturerMajorRoles { get; set; } = new List<LecturerMajorRole>();
}
