using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("CourseCategory")]
public class CourseCategory
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("course_category_id")]
    public int CourseCategoryId { get; set; }
    [Column("major_master_id")]
    public int MajorMasterId { get; set; }
    [Column("name_th")]
    public string NameTh { get; set; } = string.Empty;
    [Column("name_en")]
    public string? NameEn { get; set; }
    [Column("description", TypeName = "nvarchar(max)")]
    public string? Description { get; set; }
    [Column("sort_order")]
    public int SortOrder { get; set; }
    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    public MajorMaster MajorMaster { get; set; } = null!;
    public ICollection<Course> Courses { get; set; } = new List<Course>();
}
