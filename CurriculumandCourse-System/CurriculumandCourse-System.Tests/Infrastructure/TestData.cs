using CurriculumandCourse_System.Data;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Tests.Infrastructure;

/// <summary>Builds the minimum curriculum structure that the course rules depend on.</summary>
internal sealed class TestData
{
    private static int _seq;

    public int CourseCategoryId { get; private set; }
    public int CurriculumId { get; private set; }
    public int MajorId { get; private set; }
    public int ComponentGroupId { get; private set; }

    public static async Task<TestData> CreateStructureAsync(ApiFactory factory)
    {
        var data = new TestData();
        var n = Interlocked.Increment(ref _seq);

        await factory.WithDbAsync(async db =>
        {
            var master = new MajorMaster { NameTh = $"สาขาหลัก {n}", MajorCode = $"MM{n}" };
            var category = new CourseCategory { MajorMaster = master, NameTh = $"หมวด {n}", SortOrder = n };
            var curriculum = new Curriculum
            {
                CurriculumCode = $"CUR{n}", CurriculumNameTh = $"หลักสูตร {n}",
                CurriculumYear = 2565, StartAcademicYear = 2565
            };
            var major = new Major
            {
                Curriculum = curriculum, MajorMaster = master,
                MajorCode = $"M{n}", MajorNameTh = $"สาขา {n}", SortOrder = 1
            };
            var componentType = new ComponentType { ComponentTypeNameTh = $"หมวดโครงสร้าง {n}", SortOrder = n };
            var groupType = new GroupType { GroupTypeNameTh = $"กลุ่ม {n}", ComponentType = componentType, SortOrder = 1 };
            var group = new ComponentGroup { Major = major, GroupType = groupType, SortOrder = 1 };

            db.AddRange(master, category, curriculum, major, componentType, groupType, group);
            await db.SaveChangesAsync();

            data.CourseCategoryId = category.CourseCategoryId;
            data.CurriculumId = curriculum.CurriculumId;
            data.MajorId = major.MajorId;
            data.ComponentGroupId = group.ComponentGroupId;
        });

        return data;
    }

    public async Task<int> AddCourseAsync(ApiFactory factory, byte courseType, Action<ApplicationDbContext, Course>? link = null)
    {
        var n = Interlocked.Increment(ref _seq);
        var course = new Course
        {
            CourseCategoryId = CourseCategoryId,
            CourseCode = $"9{n:D7}",
            CourseNameTh = $"วิชา {n}",
            CourseYear = 2565,
            Credit = courseType == 1 ? 0 : 3,
            CourseType = courseType,
        };

        await factory.WithDbAsync(async db =>
        {
            db.Courses.Add(course);
            await db.SaveChangesAsync();
            link?.Invoke(db, course);
            await db.SaveChangesAsync();
        });

        return course.CourseId;
    }

    public void PutInStructure(ApplicationDbContext db, Course course) =>
        db.ComponentCourses.Add(new ComponentCourse { ComponentGroupId = ComponentGroupId, CourseId = course.CourseId });

    /// <summary>Body for PUT api/Courses/{id} that keeps everything but the type.</summary>
    public object UpdateBody(ApiFactory factory, int courseId, byte courseType) => new
    {
        courseCategoryId = CourseCategoryId,
        courseCode = factory.WithDb(db => db.Courses.Find(courseId)!.CourseCode),
        courseNameTh = $"วิชา {courseId}",
        courseYear = 2565,
        credit = courseType == 1 ? 0 : 3,
        lectureHours = 0,
        practiceHours = 0,
        selfStudyHours = 0,
        status = "ACTIVE",
        courseType,
    };
}
