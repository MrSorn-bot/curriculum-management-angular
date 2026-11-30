using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

/// <summary>A course in the old curriculum paired with its equivalent course in the new curriculum.</summary>
[Table("CurriculumTransferCourse")]
public class CurriculumTransferCourse
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("curriculum_transfer_course_id")]
    public int CurriculumTransferCourseId { get; set; }

    [Column("curriculum_transfer_id")]
    public int CurriculumTransferId { get; set; }

    [Column("old_course_id")]
    public int OldCourseId { get; set; }

    [Column("new_course_id")]
    public int NewCourseId { get; set; }

    [MaxLength(500)]
    [Column("note")]
    public string? Note { get; set; }

    public CurriculumTransfer CurriculumTransfer { get; set; } = null!;
    public Course OldCourse { get; set; } = null!;
    public Course NewCourse { get; set; } = null!;
}
