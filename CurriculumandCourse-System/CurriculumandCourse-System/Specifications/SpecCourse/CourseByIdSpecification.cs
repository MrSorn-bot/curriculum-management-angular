using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.Course;

namespace CurriculumandCourse_System.Specifications.SpecCourse;

public sealed class CourseByIdSpecification
    : BaseSpecification<CurriculumManagement.Models.Course, CourseDto>
{
    public CourseByIdSpecification(int id)
        : base(c => c.CourseId == id)
    {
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
