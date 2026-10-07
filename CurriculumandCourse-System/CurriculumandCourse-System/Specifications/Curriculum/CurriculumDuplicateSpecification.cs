using Core.Specifications;

namespace CurriculumandCourse_System.Specifications.Curriculum;

public sealed class CurriculumDuplicateSpecification : BaseSpecification<CurriculumManagement.Models.Curriculum>
{
    public CurriculumDuplicateSpecification(string code, short year, int? excludeId = null)
        : base(c =>
            c.CurriculumCode == code &&
            c.CurriculumYear == year &&
            (!excludeId.HasValue || c.CurriculumId != excludeId.Value))
    {
    }
}
