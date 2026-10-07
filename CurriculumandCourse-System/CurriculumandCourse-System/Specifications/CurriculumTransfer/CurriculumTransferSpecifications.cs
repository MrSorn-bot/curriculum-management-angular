using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.CurriculumTransfer;
using Model = CurriculumManagement.Models.CurriculumTransfer;

namespace CurriculumandCourse_System.Specifications.CurriculumTransfer;

public sealed class CurriculumTransferByIdSpecification : BaseSpecification<Model, CurriculumTransferDto>
{
    public CurriculumTransferByIdSpecification(int id) : base(x => x.CurriculumTransferId == id)
    {
        ApplySelect(x => new CurriculumTransferDto
        {
            CurriculumTransferId = x.CurriculumTransferId,
            OldCurriculumId = x.OldCurriculumId,
            OldCurriculumCode = x.OldCurriculum.CurriculumCode,
            OldCurriculumNameTh = x.OldCurriculum.CurriculumNameTh,
            OldCurriculumYear = x.OldCurriculum.CurriculumYear,
            NewCurriculumId = x.NewCurriculumId,
            NewCurriculumCode = x.NewCurriculum.CurriculumCode,
            NewCurriculumNameTh = x.NewCurriculum.CurriculumNameTh,
            NewCurriculumYear = x.NewCurriculum.CurriculumYear,
            ComparisonFilePaths = x.ComparisonFilePaths,
            Status = x.Status
        });
    }
}

public sealed class CurriculumTransferListSpecification : BaseSpecification<Model, CurriculumTransferDto>
{
    public CurriculumTransferListSpecification(CurriculumTransferQueryParams q) : base(x =>
        (!q.OldCurriculumId.HasValue || x.OldCurriculumId == q.OldCurriculumId) &&
        (!q.NewCurriculumId.HasValue || x.NewCurriculumId == q.NewCurriculumId) &&
        (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
        (string.IsNullOrWhiteSpace(q.Search) ||
         x.OldCurriculum.CurriculumCode.Contains(q.Search) ||
         x.OldCurriculum.CurriculumNameTh.Contains(q.Search) ||
         x.NewCurriculum.CurriculumCode.Contains(q.Search) ||
         x.NewCurriculum.CurriculumNameTh.Contains(q.Search)))
    {
        if (q.Sort == "yearDesc")
            ApplyOrderByDescending(x => x.NewCurriculum.CurriculumYear);
        else
            ApplyOrderBy(x => x.OldCurriculum.CurriculumYear);

        var page = q.PageIndex < 1 ? 1 : q.PageIndex;
        var size = q.PageSize < 1 ? 20 : q.PageSize;
        ApplyPaging((page - 1) * size, size);

        ApplySelect(x => new CurriculumTransferDto
        {
            CurriculumTransferId = x.CurriculumTransferId,
            OldCurriculumId = x.OldCurriculumId,
            OldCurriculumCode = x.OldCurriculum.CurriculumCode,
            OldCurriculumNameTh = x.OldCurriculum.CurriculumNameTh,
            OldCurriculumYear = x.OldCurriculum.CurriculumYear,
            NewCurriculumId = x.NewCurriculumId,
            NewCurriculumCode = x.NewCurriculum.CurriculumCode,
            NewCurriculumNameTh = x.NewCurriculum.CurriculumNameTh,
            NewCurriculumYear = x.NewCurriculum.CurriculumYear,
            ComparisonFilePaths = x.ComparisonFilePaths,
            Status = x.Status
        });
    }
}

public sealed class CurriculumTransferDuplicateSpecification : BaseSpecification<Model>
{
    public CurriculumTransferDuplicateSpecification(int oldId, int newId, int? excludeId = null)
        : base(x => x.OldCurriculumId == oldId &&
                    x.NewCurriculumId == newId &&
                    (!excludeId.HasValue || x.CurriculumTransferId != excludeId)) { }
}
