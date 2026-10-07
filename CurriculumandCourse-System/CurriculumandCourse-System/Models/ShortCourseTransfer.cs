using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("ShortCourseTransfer")]
public class ShortCourseTransfer
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("short_course_transfer_id")]
    public int ShortCourseTransferId { get; set; }

    [Column("source_course_id")]
    public int SourceCourseId { get; set; }

    [Column("component_group_id")]
    public int? ComponentGroupId { get; set; }

    [Column("target_course_id")]
    public int TargetCourseId { get; set; }

    [Column("transfer_credits")]
    public int TransferCredits { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    public Course SourceCourse { get; set; } = null!;
    public ComponentGroup? ComponentGroup { get; set; }
    public Course TargetCourse { get; set; } = null!;
}
