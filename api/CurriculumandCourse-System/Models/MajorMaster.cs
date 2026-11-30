using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("MajorMaster")]
public class MajorMaster
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("major_master_id")]
    public int MajorMasterId { get; set; }

    [Column("major_code")]
    public string? MajorCode { get; set; }
    [Column("name_th")]
    public string NameTh { get; set; } = string.Empty;
    [Column("name_en")]
    public string? NameEn { get; set; }
    [Column("description", TypeName = "nvarchar(max)")]
    public string? Description { get; set; }
    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    public ICollection<Major> Majors { get; set; } = new List<Major>();
    public ICollection<CourseCategory> CourseCategories { get; set; } = new List<CourseCategory>();
}
