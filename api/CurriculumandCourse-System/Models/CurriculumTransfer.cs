using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurriculumManagement.Models;

[Table("CurriculumTransfer")]
public class CurriculumTransfer
{
    [Key, DatabaseGenerated(DatabaseGeneratedOption.Identity), Column("curriculum_transfer_id")]
    public int CurriculumTransferId { get; set; }

    [Column("old_curriculum_id")]
    public int OldCurriculumId { get; set; }

    [Column("new_curriculum_id")]
    public int NewCurriculumId { get; set; }

    // Multiple stored PDF paths are separated with |.
    [Column("comparison_file_paths", TypeName = "nvarchar(max)")]
    public string? ComparisonFilePaths { get; set; }

    [Column("status")]
    public string Status { get; set; } = "ACTIVE";

    public Curriculum OldCurriculum { get; set; } = null!;
    public Curriculum NewCurriculum { get; set; } = null!;
    public ICollection<CurriculumTransferCourse> CoursePairs { get; set; } = new List<CurriculumTransferCourse>();
}
