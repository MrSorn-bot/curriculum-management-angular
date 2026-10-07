using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("CourseCodeRequests")]
public class CourseCodeRequest
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    [Column("course_code_request_id")]
    public int CourseCodeRequestId { get; set; }

    [Column("course_id")]
    public int CourseId { get; set; }

    public Course Course { get; set; } = null!;

    [Column("requester_unit")]
    public string? RequesterUnit { get; set; }

    [Column("request_date")]
    public DateTime? RequestDate { get; set; }

    [Column("source_detail")]
    public string? SourceDetail { get; set; }

    [Required]
    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    [Column("remark")]
    public string? Remark { get; set; }
}
