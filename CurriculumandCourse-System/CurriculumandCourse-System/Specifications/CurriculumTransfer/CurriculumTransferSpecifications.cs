using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.CurriculumTransfer;
using Model = CurriculumManagement.Models.CurriculumTransfer;
using CourseModel = CurriculumManagement.Models.Course;
using PairModel = CurriculumManagement.Models.CurriculumTransferCourse;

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
            CoursePairCount = x.CoursePairs.Count,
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
            CoursePairCount = x.CoursePairs.Count,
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

public sealed class CurriculumTransferCoursesSpecification : BaseSpecification<PairModel, CurriculumTransferCourseDto>
{
    public CurriculumTransferCoursesSpecification(int transferId) : base(x => x.CurriculumTransferId == transferId)
    {
        ApplyOrderBy(x => x.OldCourse.CourseCode!);

        ApplySelect(x => new CurriculumTransferCourseDto
        {
            CurriculumTransferCourseId = x.CurriculumTransferCourseId,
            CurriculumTransferId = x.CurriculumTransferId,
            OldCourseId = x.OldCourseId,
            OldCourseCode = x.OldCourse.CourseCode,
            OldCourseNameTh = x.OldCourse.CourseNameTh,
            OldCourseNameEn = x.OldCourse.CourseNameEn,
            OldCourseCredit = x.OldCourse.Credit,
            NewCourseId = x.NewCourseId,
            NewCourseCode = x.NewCourse.CourseCode,
            NewCourseNameTh = x.NewCourse.CourseNameTh,
            NewCourseNameEn = x.NewCourse.CourseNameEn,
            NewCourseCredit = x.NewCourse.Credit,
            Note = x.Note
        });
    }
}

public sealed class CurriculumTransferCourseByIdSpecification : BaseSpecification<PairModel>
{
    public CurriculumTransferCourseByIdSpecification(int transferId, int pairId)
        : base(x => x.CurriculumTransferId == transferId && x.CurriculumTransferCourseId == pairId) { }
}

public sealed class CurriculumTransferCourseDuplicateSpecification : BaseSpecification<PairModel>
{
    public CurriculumTransferCourseDuplicateSpecification(int transferId, int oldCourseId, int newCourseId)
        : base(x => x.CurriculumTransferId == transferId &&
                    x.OldCourseId == oldCourseId &&
                    x.NewCourseId == newCourseId) { }
}

public sealed class CurriculumTransferHasCoursesSpecification : BaseSpecification<PairModel>
{
    public CurriculumTransferHasCoursesSpecification(int transferId)
        : base(x => x.CurriculumTransferId == transferId) { }
}

/// <summary>Courses placed in any component group of any major in the curriculum.</summary>
public sealed class CurriculumCourseOptionsSpecification : BaseSpecification<CourseModel, CurriculumCourseOptionDto>
{
    public CurriculumCourseOptionsSpecification(int curriculumId)
        : base(x => x.ComponentCourses.Any(cc => cc.ComponentGroup.Major.CurriculumId == curriculumId))
    {
        ApplyOrderBy(x => x.CourseCode!);

        ApplySelect(x => new CurriculumCourseOptionDto
        {
            CourseId = x.CourseId,
            CourseCode = x.CourseCode,
            CourseNameTh = x.CourseNameTh,
            CourseNameEn = x.CourseNameEn,
            Credit = x.Credit
        });
    }
}

public sealed class CourseInCurriculumSpecification : BaseSpecification<CourseModel>
{
    public CourseInCurriculumSpecification(int courseId, int curriculumId)
        : base(x => x.CourseId == courseId &&
                    x.ComponentCourses.Any(cc => cc.ComponentGroup.Major.CurriculumId == curriculumId)) { }
}
