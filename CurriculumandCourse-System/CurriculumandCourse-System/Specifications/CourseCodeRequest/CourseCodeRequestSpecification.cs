using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.CourseCodeRequest;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Specifications.CourseCodeRequest;

public sealed class CourseCodeRequestSpecification
    : BaseSpecification<CurriculumManagement.Models.CourseCodeRequest, CourseCodeRequestDto>
{
    public CourseCodeRequestSpecification(CourseCodeRequestQueryParams query)
        : base(x =>
            (!query.CourseId.HasValue || x.CourseId == query.CourseId.Value) &&
            (string.IsNullOrWhiteSpace(query.Status) || x.Status == query.Status) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             (x.RequesterUnit != null && x.RequesterUnit.Contains(query.Search)) ||
             (x.SourceDetail != null && x.SourceDetail.Contains(query.Search)) ||
             (x.Remark != null && x.Remark.Contains(query.Search)) ||
             (x.Course.CourseCode != null && x.Course.CourseCode.Contains(query.Search)) ||
             x.Course.CourseNameTh.Contains(query.Search)))
    {
        switch (query.Sort)
        {
            case "requestDateAsc":
                ApplyOrderBy(x => x.RequestDate!);
                break;
            case "requesterUnitAsc":
                ApplyOrderBy(x => x.RequesterUnit!);
                break;
            case "requesterUnitDesc":
                ApplyOrderByDescending(x => x.RequesterUnit!);
                break;
            default:
                ApplyOrderByDescending(x => x.RequestDate!);
                break;
        }

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;
        ApplyPaging((pageIndex - 1) * pageSize, pageSize);

        ApplySelect(x => new CourseCodeRequestDto
        {
            CourseCodeRequestId = x.CourseCodeRequestId,
            CourseId = x.CourseId,
            CourseCode = x.Course.CourseCode,
            CourseNameTh = x.Course.CourseNameTh,
            CourseYear = x.Course.CourseYear,
            RequesterUnit = x.RequesterUnit,
            RequestDate = x.RequestDate,
            SourceDetail = x.SourceDetail,
            Status = x.Status,
            Remark = x.Remark
        });
    }
}

public sealed class CourseCodeRequestByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.CourseCodeRequest, CourseCodeRequestDto>
{
    public CourseCodeRequestByIdSpecification(int id)
        : base(x => x.CourseCodeRequestId == id)
    {
        ApplySelect(x => new CourseCodeRequestDto
        {
            CourseCodeRequestId = x.CourseCodeRequestId,
            CourseId = x.CourseId,
            CourseCode = x.Course.CourseCode,
            CourseNameTh = x.Course.CourseNameTh,
            CourseYear = x.Course.CourseYear,
            RequesterUnit = x.RequesterUnit,
            RequestDate = x.RequestDate,
            SourceDetail = x.SourceDetail,
            Status = x.Status,
            Remark = x.Remark
        });
    }
}

public sealed class DuplicateCourseCodeRequestSpecification
    : BaseSpecification<CurriculumManagement.Models.CourseCodeRequest>
{
    public DuplicateCourseCodeRequestSpecification(int courseId, string requesterUnit, int? excludeId = null)
        : base(x =>
            x.CourseId == courseId &&
            x.RequesterUnit != null &&
            x.RequesterUnit.Trim().ToUpper() == requesterUnit.Trim().ToUpper() &&
            (!excludeId.HasValue || x.CourseCodeRequestId != excludeId.Value))
    {
    }
}

/// <summary>(course, major) usages derived from the curriculum structure; may repeat per component group.</summary>
public sealed class CourseCurriculumUsageSpecification
    : BaseSpecification<ComponentCourse, CourseCurriculumUsageDto>
{
    public CourseCurriculumUsageSpecification(int? courseId)
        : base(x => !courseId.HasValue || x.CourseId == courseId.Value)
    {
        ApplySelect(x => new CourseCurriculumUsageDto
        {
            CourseId = x.CourseId,
            CourseCode = x.Course.CourseCode,
            CourseNameTh = x.Course.CourseNameTh,
            CourseYear = x.Course.CourseYear,
            MajorId = x.ComponentGroup.MajorId,
            MajorNameTh = x.ComponentGroup.Major.MajorNameTh,
            CurriculumId = x.ComponentGroup.Major.CurriculumId,
            CurriculumCode = x.ComponentGroup.Major.Curriculum.CurriculumCode,
            CurriculumNameTh = x.ComponentGroup.Major.Curriculum.CurriculumNameTh,
            CurriculumYear = x.ComponentGroup.Major.Curriculum.CurriculumYear
        });
    }
}
