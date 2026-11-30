using Core.Specifications;
using CurriculumandCourse_System.Models.DTOs.ComponentCourse;

namespace CurriculumandCourse_System.Specifications.SpecComponentCourse;

public sealed class ComponentCourseByKeyDtoSpecification
    : BaseSpecification<CurriculumManagement.Models.ComponentCourse, ComponentCourseDto>
{
    public ComponentCourseByKeyDtoSpecification(int componentGroupId, int courseId)
        : base(cc => cc.ComponentGroupId == componentGroupId && cc.CourseId == courseId)
    {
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
