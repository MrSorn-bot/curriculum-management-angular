using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Tests.Infrastructure;
using CurriculumManagement.Models;

namespace CurriculumandCourse_System.Tests;

/// <summary>A3 (course type changes) and A4 (delete guards).</summary>
public class CourseRulesTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly Lazy<Task<HttpClient>> _staff;

    public CourseRulesTests(ApiFactory factory)
    {
        _factory = factory;
        _staff = new Lazy<Task<HttpClient>>(async () =>
        {
            var name = $"staff-{Guid.NewGuid():N}"[..20];
            await _factory.CreateUserAsync(name, AppRoles.Staff);
            return await _factory.CreateClientForAsync(name);
        });
    }

    private static async Task<string> MessageOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Dictionary<string, string>>())!["message"];

    [Fact]
    public async Task Course_in_structure_cannot_become_a_short_course()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var courseId = await data.AddCourseAsync(_factory, courseType: 0, data.PutInStructure);

        var response = await (await _staff.Value).PutAsJsonAsync($"api/Courses/{courseId}", data.UpdateBody(_factory, courseId, 1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("โครงสร้างหลักสูตร", await MessageOf(response));
        Assert.Equal(0, _factory.WithDb(db => db.Courses.Find(courseId)!.CourseType));
    }

    [Fact]
    public async Task Unused_course_can_change_type()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var courseId = await data.AddCourseAsync(_factory, courseType: 0);

        var response = await (await _staff.Value).PutAsJsonAsync($"api/Courses/{courseId}", data.UpdateBody(_factory, courseId, 2));

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        Assert.Equal(2, _factory.WithDb(db => db.Courses.Find(courseId)!.CourseType));
    }

    [Fact]
    public async Task Short_course_used_as_transfer_source_must_stay_short()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var targetId = await data.AddCourseAsync(_factory, courseType: 0);
        var sourceId = await data.AddCourseAsync(_factory, courseType: 1, (db, source) =>
            db.ShortCourseTransfers.Add(new ShortCourseTransfer { SourceCourseId = source.CourseId, TargetCourseId = targetId }));

        var response = await (await _staff.Value).PutAsJsonAsync($"api/Courses/{sourceId}", data.UpdateBody(_factory, sourceId, 0));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("รายวิชาต้นทาง", await MessageOf(response));
    }

    [Fact]
    public async Task Deleting_a_course_used_in_a_short_course_transfer_gives_a_Thai_conflict()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var targetId = await data.AddCourseAsync(_factory, courseType: 0);
        await data.AddCourseAsync(_factory, courseType: 1, (db, source) =>
            db.ShortCourseTransfers.Add(new ShortCourseTransfer { SourceCourseId = source.CourseId, TargetCourseId = targetId }));

        var response = await (await _staff.Value).DeleteAsync($"api/Courses/{targetId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("การเทียบโอนหลักสูตรระยะสั้น", await MessageOf(response));
        Assert.NotNull(_factory.WithDb(db => db.Courses.Find(targetId)));
    }

    [Fact]
    public async Task Deleting_an_unused_course_works()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var courseId = await data.AddCourseAsync(_factory, courseType: 0);

        var response = await (await _staff.Value).DeleteAsync($"api/Courses/{courseId}");

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Deleting_a_curriculum_that_still_has_majors_gives_a_Thai_conflict()
    {
        var data = await TestData.CreateStructureAsync(_factory);

        var response = await (await _staff.Value).DeleteAsync($"api/Curriculums/{data.CurriculumId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("สาขาวิชา", await MessageOf(response));
    }
}
