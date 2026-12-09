using CurriculumandCourse_System.Models.DTOs.Common;
using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.Course;

namespace CurriculumandCourse_System.Specifications.SpecCourse;

public sealed class CourseListSpecification
    : BaseSpecification<CurriculumManagement.Models.Course, CourseDto>
{
    public CourseListSpecification(CourseQueryParams query, int? searchedCourseId = null)
        : base(c =>
            (!query.MajorMasterId.HasValue || c.CourseCategory.MajorMasterId == query.MajorMasterId.Value) &&
            (!query.CourseCategoryId.HasValue || c.CourseCategoryId == query.CourseCategoryId.Value) &&

            (string.IsNullOrWhiteSpace(query.Status) ||
             c.Status == query.Status) &&

            (!query.CourseType.HasValue ||
             c.CourseType == query.CourseType.Value) &&

            (!query.ExcludeShortCourses || c.CourseType != 1) &&

            (!query.CourseYear.HasValue ||
             c.CourseYear == query.CourseYear.Value))
    {
        // ค้นหาหลายคำ: ทุกคำต้องพบในรหัส / ชื่อ / คำอธิบาย / ปีรายวิชา
        var search = SearchTerms.MatchAll<CurriculumManagement.Models.Course>(query.Search, term => c =>
            (c.CourseCode != null && c.CourseCode.Contains(term)) ||
            c.CourseNameTh.Contains(term) ||
            (c.CourseNameEn != null && c.CourseNameEn.Contains(term)) ||
            (c.DescriptionTh != null && c.DescriptionTh.Contains(term)) ||
            (c.DescriptionEn != null && c.DescriptionEn.Contains(term)) ||
            (c.CourseYear != null && c.CourseYear.Value.ToString().Contains(term)));
        if (search is not null && searchedCourseId.HasValue)
        {
            var id = searchedCourseId.Value;
            search = search.OrElse(c => c.CourseId == id);
        }
        AddCriteria(search);

        switch (query.Sort)
        {
            case "courseCodeDesc":
                ApplyOrderByDescending(c => c.CourseCode!);
                break;

            case "courseNameAsc":
                ApplyOrderBy(c => c.CourseNameTh);
                break;

            case "courseNameDesc":
                ApplyOrderByDescending(c => c.CourseNameTh);
                break;

            case "creditsAsc":
                ApplyOrderBy(c => c.Credit);
                break;

            case "creditsDesc":
                ApplyOrderByDescending(c => c.Credit);
                break;

            case "majorMasterAsc":
                ApplyOrderBy(c => c.CourseCategory.MajorMaster.NameTh);
                break;
            case "majorMasterDesc":
                ApplyOrderByDescending(c => c.CourseCategory.MajorMaster.NameTh);
                break;

            default:
                ApplyOrderBy(c => c.CourseCode!);
                break;
        }


        ApplyPaging(query.Skip(), query.PageSize);

        ApplySelect(c => new CourseDto
        {
            CourseId = c.CourseId,

            CourseCategoryId = c.CourseCategoryId,
            CourseCategoryNameTh = c.CourseCategory.NameTh,
            MajorMasterId = c.CourseCategory.MajorMasterId,
            MajorMasterCode = c.CourseCategory.MajorMaster.MajorCode,
            MajorMasterNameTh = c.CourseCategory.MajorMaster.NameTh,

            CourseCode = c.CourseCode,
            CourseNameTh = c.CourseNameTh,
            CourseNameEn = c.CourseNameEn,
            CourseYear = c.CourseYear,

            Credit = c.Credit,
            LectureHours = c.LectureHours,
            PracticeHours = c.PracticeHours,
            SelfStudyHours = c.SelfStudyHours,

            DescriptionTh = c.DescriptionTh,
            DescriptionEn = c.DescriptionEn,

            Status = c.Status,
            CourseType = c.CourseType
        });
    }
}
