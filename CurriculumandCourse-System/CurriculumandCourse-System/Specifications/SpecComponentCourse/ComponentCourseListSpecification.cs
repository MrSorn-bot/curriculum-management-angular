using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.ComponentCourse;

namespace CurriculumandCourse_System.Specifications.SpecComponentCourse;

public sealed class ComponentCourseListSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentCourse, ComponentCourseDto>
{
    public ComponentCourseListSpecification(ComponentCourseQueryParams query)
        : base(cc =>
            (!query.CurriculumId.HasValue || cc.ComponentGroup.Major.CurriculumId == query.CurriculumId.Value) &&
            (!query.MajorId.HasValue || cc.ComponentGroup.MajorId == query.MajorId.Value) &&
            (!query.ComponentTypeId.HasValue || cc.ComponentGroup.GroupType.ComponentTypeId == query.ComponentTypeId.Value) &&
            (!query.GroupTypeId.HasValue || cc.ComponentGroup.GroupTypeId == query.GroupTypeId.Value) &&
            (!query.ComponentGroupId.HasValue || cc.ComponentGroupId == query.ComponentGroupId.Value) &&
            (!query.CourseId.HasValue || cc.CourseId == query.CourseId.Value) &&
            (!query.CourseYear.HasValue || cc.Course.CourseYear == query.CourseYear.Value) &&
            (!query.MajorMasterId.HasValue || cc.Course.CourseCategory.MajorMasterId == query.MajorMasterId.Value) &&
            (!query.CourseCategoryId.HasValue || cc.Course.CourseCategoryId == query.CourseCategoryId.Value) &&
            (!query.Credit.HasValue || cc.Course.Credit == query.Credit.Value) &&
            (string.IsNullOrWhiteSpace(query.Status) || cc.Course.Status == query.Status) &&
            (!query.CourseType.HasValue || cc.Course.CourseType == query.CourseType.Value) &&
            (string.IsNullOrWhiteSpace(query.Search) ||
             (cc.Course.CourseCode != null && cc.Course.CourseCode.Contains(query.Search)) ||
             cc.Course.CourseNameTh.Contains(query.Search) ||
             (cc.Course.CourseNameEn != null && cc.Course.CourseNameEn.Contains(query.Search))))
    {
        var sortBy = query.SortBy ?? query.Sort;
        var descending = string.Equals(query.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        switch (sortBy)
        {
            case "courseCode": if (descending) ApplyOrderByDescending(cc => cc.Course.CourseCode); else ApplyOrderBy(cc => cc.Course.CourseCode); break;
            case "courseNameTh": if (descending) ApplyOrderByDescending(cc => cc.Course.CourseNameTh); else ApplyOrderBy(cc => cc.Course.CourseNameTh); break;
            case "credit": if (descending) ApplyOrderByDescending(cc => cc.Course.Credit); else ApplyOrderBy(cc => cc.Course.Credit); break;
            case "courseType": if (descending) ApplyOrderByDescending(cc => cc.Course.CourseType); else ApplyOrderBy(cc => cc.Course.CourseType); break;
            case "courseCodeDesc": ApplyOrderByDescending(cc => cc.Course.CourseCode); break;
            case "courseNameAsc": ApplyOrderBy(cc => cc.Course.CourseNameTh); break;
            case "courseNameDesc": ApplyOrderByDescending(cc => cc.Course.CourseNameTh); break;
            case "creditsAsc": ApplyOrderBy(cc => cc.Course.Credit); break;
            case "creditsDesc": ApplyOrderByDescending(cc => cc.Course.Credit); break;
            default: ApplyOrderBy(cc => cc.Course.CourseCode); break;
        }
        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;
        ApplyPaging((pageIndex - 1) * pageSize, pageSize);
        ApplySelect(cc => new ComponentCourseDto
        {
            ComponentGroupId = cc.ComponentGroupId, CourseId = cc.CourseId,
            CourseYear = cc.Course.CourseYear,
            CourseCode = cc.Course.CourseCode, CourseNameTh = cc.Course.CourseNameTh,
            CourseNameEn = cc.Course.CourseNameEn, Credit = cc.Course.Credit,
            LectureHours = cc.Course.LectureHours, PracticeHours = cc.Course.PracticeHours,
            SelfStudyHours = cc.Course.SelfStudyHours,
            CourseCategoryId = cc.Course.CourseCategoryId,
            CourseCategoryNameTh = cc.Course.CourseCategory.NameTh,
            MajorMasterId = cc.Course.CourseCategory.MajorMasterId,
            MajorMasterNameTh = cc.Course.CourseCategory.MajorMaster.NameTh,
            CourseStatus = cc.Course.Status,
            CourseType = cc.Course.CourseType,
            GroupTypeId = cc.ComponentGroup.GroupTypeId,
            GroupTypeNameTh = cc.ComponentGroup.GroupType.GroupTypeNameTh,
            ComponentGroupMinCredits = cc.ComponentGroup.MinCredits,
            ComponentTypeId = cc.ComponentGroup.GroupType.ComponentTypeId,
            ComponentTypeNameTh = cc.ComponentGroup.GroupType.ComponentType!.ComponentTypeNameTh,
            MajorId = cc.ComponentGroup.MajorId, MajorNameTh = cc.ComponentGroup.Major.MajorNameTh,
            CurriculumId = cc.ComponentGroup.Major.CurriculumId,
            CurriculumCode = cc.ComponentGroup.Major.Curriculum.CurriculumCode,
            CurriculumNameTh = cc.ComponentGroup.Major.Curriculum.CurriculumNameTh,
        });
    }
}
