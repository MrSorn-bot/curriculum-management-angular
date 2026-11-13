using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.ShortCourseTransfer;
using CurriculumManagement.Models;
using Model = CurriculumManagement.Models.ShortCourseTransfer;

namespace CurriculumandCourse_System.Specifications.ShortCourseTransfer;

public sealed class ShortCourseTransferByIdSpecification : BaseSpecification<Model, ShortCourseTransferDto>
{
    public ShortCourseTransferByIdSpecification(int id) : base(x => x.ShortCourseTransferId == id)
    {
        AddInclude(x => x.SourceCourse);
        AddInclude(x => x.TargetCourse);
        ApplySelect(x => new ShortCourseTransferDto
        {
            ShortCourseTransferId = x.ShortCourseTransferId,
            SourceCourseId = x.SourceCourseId,
            SourceCourseCode = x.SourceCourse.CourseCode,
            SourceCourseNameTh = x.SourceCourse.CourseNameTh,
            SourceCourseNameEn = x.SourceCourse.CourseNameEn,
            TargetCourseId = x.TargetCourseId,
            TargetCourseCode = x.TargetCourse.CourseCode,
            TargetCourseNameTh = x.TargetCourse.CourseNameTh,
            TargetCourseNameEn = x.TargetCourse.CourseNameEn,
            TargetCourseCategoryNameTh = x.TargetCourse.CourseCategory.NameTh,
            TargetCourseMajorMasterNameTh = x.TargetCourse.CourseCategory.MajorMaster.NameTh,
            TargetCourseCredit = x.TargetCourse.Credit,
            TransferCredits = x.TransferCredits,
            Status = x.Status
        });
    }
}

public sealed class ShortCourseTransferListSpecification : BaseSpecification<Model, ShortCourseTransferDto>
{
    public ShortCourseTransferListSpecification(ShortCourseTransferQueryParams q, int? searchedId) : base(x =>
        (!q.SourceCourseId.HasValue || x.SourceCourseId == q.SourceCourseId.Value) &&
        (!q.TargetCourseId.HasValue || x.TargetCourseId == q.TargetCourseId.Value) &&
        (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
        (string.IsNullOrWhiteSpace(q.Search) ||
         (q.SourceCourseId.HasValue
             ? ((searchedId.HasValue && x.TargetCourseId == searchedId.Value) ||
                (x.TargetCourse.CourseCode != null && x.TargetCourse.CourseCode.Contains(q.Search)) ||
                x.TargetCourse.CourseNameTh.Contains(q.Search) ||
                (x.TargetCourse.CourseNameEn != null && x.TargetCourse.CourseNameEn.Contains(q.Search)))
             : ((searchedId.HasValue && (x.SourceCourseId == searchedId.Value || x.TargetCourseId == searchedId.Value)) ||
                (x.SourceCourse.CourseCode != null && x.SourceCourse.CourseCode.Contains(q.Search)) ||
                x.SourceCourse.CourseNameTh.Contains(q.Search) ||
                (x.SourceCourse.CourseNameEn != null && x.SourceCourse.CourseNameEn.Contains(q.Search)) ||
                (x.TargetCourse.CourseCode != null && x.TargetCourse.CourseCode.Contains(q.Search)) ||
                x.TargetCourse.CourseNameTh.Contains(q.Search) ||
                (x.TargetCourse.CourseNameEn != null && x.TargetCourse.CourseNameEn.Contains(q.Search))))))
    {
        AddInclude(x => x.SourceCourse);
        AddInclude(x => x.TargetCourse);
        var descending = string.Equals(q.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        switch (q.SortBy)
        {
            case "sourceCourseNameTh": if (descending) ApplyOrderByDescending(x => x.SourceCourse.CourseNameTh); else ApplyOrderBy(x => x.SourceCourse.CourseNameTh); break;
            case "targetCourseNameTh": if (descending) ApplyOrderByDescending(x => x.TargetCourse.CourseNameTh); else ApplyOrderBy(x => x.TargetCourse.CourseNameTh); break;
            case "targetCourseCode": if (descending) ApplyOrderByDescending(x => x.TargetCourse.CourseCode!); else ApplyOrderBy(x => x.TargetCourse.CourseCode!); break;
            case "transferCredits": if (descending) ApplyOrderByDescending(x => x.TransferCredits); else ApplyOrderBy(x => x.TransferCredits); break;
            case "status": if (descending) ApplyOrderByDescending(x => x.Status); else ApplyOrderBy(x => x.Status); break;
            case "id":
            case "shortCourseTransferId": if (descending) ApplyOrderByDescending(x => x.ShortCourseTransferId); else ApplyOrderBy(x => x.ShortCourseTransferId); break;
            default: ApplyOrderByDescending(x => x.ShortCourseTransferId); break;
        }
        var page = q.PageIndex < 1 ? 1 : q.PageIndex;
        var size = q.PageSize < 1 ? 20 : q.PageSize;
        ApplyPaging((page - 1) * size, size);
        ApplySelect(x => new ShortCourseTransferDto
        {
            ShortCourseTransferId = x.ShortCourseTransferId,
            SourceCourseId = x.SourceCourseId,
            SourceCourseCode = x.SourceCourse.CourseCode,
            SourceCourseNameTh = x.SourceCourse.CourseNameTh,
            SourceCourseNameEn = x.SourceCourse.CourseNameEn,
            TargetCourseId = x.TargetCourseId,
            TargetCourseCode = x.TargetCourse.CourseCode,
            TargetCourseNameTh = x.TargetCourse.CourseNameTh,
            TargetCourseNameEn = x.TargetCourse.CourseNameEn,
            TargetCourseCategoryNameTh = x.TargetCourse.CourseCategory.NameTh,
            TargetCourseMajorMasterNameTh = x.TargetCourse.CourseCategory.MajorMaster.NameTh,
            TargetCourseCredit = x.TargetCourse.Credit,
            TransferCredits = x.TransferCredits,
            Status = x.Status
        });
    }
}

public sealed class ShortCourseTransferSourcesSpecification : BaseSpecification<Course, ShortCourseTransferSourceSummaryDto>
{
    public ShortCourseTransferSourcesSpecification(ShortCourseTransferSourceQueryParams q, int? searchedId)
        : base(x =>
            x.CourseType == 1 &&
            (string.IsNullOrWhiteSpace(q.Status) || x.Status == q.Status) &&
            (string.IsNullOrWhiteSpace(q.Search) ||
             (searchedId.HasValue && x.CourseId == searchedId.Value) ||
             (x.CourseCode != null && x.CourseCode.Contains(q.Search)) ||
             x.CourseNameTh.Contains(q.Search) ||
             (x.CourseNameEn != null && x.CourseNameEn.Contains(q.Search))))
    {
        ApplySelect(x => new ShortCourseTransferSourceSummaryDto
        {
            SourceCourseId = x.CourseId,
            SourceCourseCode = x.CourseCode,
            SourceCourseNameTh = x.CourseNameTh,
            SourceCourseNameEn = x.CourseNameEn,
            SourceCourseYear = x.CourseYear,
            SourceCourseStatus = x.Status
        });
    }
}

public sealed class ShortCourseTransferAggregateRowsSpecification : BaseSpecification<Model, ShortCourseTransferDto>
{
    public ShortCourseTransferAggregateRowsSpecification(IReadOnlyCollection<int> sourceCourseIds)
        : base(x => sourceCourseIds.Contains(x.SourceCourseId))
    {
        ApplySelect(x => new ShortCourseTransferDto
        {
            SourceCourseId = x.SourceCourseId,
            TargetCourseId = x.TargetCourseId,
            TransferCredits = x.TransferCredits,
            Status = x.Status
        });
    }
}

public sealed class ShortCourseTransferDuplicateSpecification : BaseSpecification<Model>
{
    public ShortCourseTransferDuplicateSpecification(int sourceId, int targetId, int? excludeId = null)
        : base(x => x.SourceCourseId == sourceId && x.TargetCourseId == targetId &&
                    (!excludeId.HasValue || x.ShortCourseTransferId != excludeId.Value)) { }
}

public sealed class ShortCourseTransfersBySourceSpecification : BaseSpecification<Model>
{
    public ShortCourseTransfersBySourceSpecification(int sourceCourseId)
        : base(x => x.SourceCourseId == sourceCourseId) { }
}

public sealed class TargetCourseOptionsSpecification : BaseSpecification<Course, TargetCourseOptionDto>
{
    public TargetCourseOptionsSpecification(TargetCourseOptionQueryParams q, int? searchedCourseId)
        : base(x => x.CourseType == 0 &&
            (string.IsNullOrWhiteSpace(q.Search) ||
             (searchedCourseId.HasValue && x.CourseId == searchedCourseId.Value) ||
             (x.CourseCode != null && x.CourseCode.Contains(q.Search)) ||
             x.CourseNameTh.Contains(q.Search) ||
             (x.CourseNameEn != null && x.CourseNameEn.Contains(q.Search))))
    {
        ApplyOrderBy(x => x.CourseCode!);
        ApplySelect(x => new TargetCourseOptionDto
        {
            CourseId = x.CourseId,
            CourseCode = x.CourseCode,
            CourseNameTh = x.CourseNameTh,
            CourseNameEn = x.CourseNameEn,
            Credit = x.Credit
        });
    }
}
