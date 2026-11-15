using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Tests.Infrastructure;

namespace CurriculumandCourse_System.Tests;

/// <summary>
/// Part C: the controllers that were reformatted (and lost their duplicated try/catch) must answer
/// exactly as before: same status codes and the same { message } body.
/// </summary>
public class RefactorBehaviourTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly Lazy<Task<HttpClient>> _staff;

    public RefactorBehaviourTests(ApiFactory factory)
    {
        _factory = factory;
        _staff = new Lazy<Task<HttpClient>>(async () =>
        {
            var name = $"rb-{Guid.NewGuid():N}"[..16];
            await _factory.CreateUserAsync(name, AppRoles.Staff);
            return await _factory.CreateClientForAsync(name);
        });
    }

    private static async Task<string> MessageOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Dictionary<string, object>>())!["message"].ToString()!;

    [Fact]
    public async Task CourseCategory_duplicate_name_is_still_400_not_409()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var client = await _staff.Value;
        var masterId = _factory.WithDb(db => db.CourseCategories.Find(data.CourseCategoryId)!.MajorMasterId);
        var body = new { majorMasterId = masterId, nameTh = "หมวดซ้ำ-" + Guid.NewGuid().ToString("N")[..6] };

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("api/CourseCategories", body)).StatusCode);
        var duplicate = await client.PostAsJsonAsync("api/CourseCategories", body);

        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
        Assert.Contains("มีอยู่แล้ว", await MessageOf(duplicate));
    }

    [Fact]
    public async Task CourseCategory_validation_error_is_400_with_message()
    {
        var response = await (await _staff.Value).PostAsJsonAsync("api/CourseCategories", new { majorMasterId = 999999, nameTh = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("ไม่พบสาขาวิชาหลัก", await MessageOf(response));
    }

    [Fact]
    public async Task CourseCategory_delete_in_use_is_409()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        await data.AddCourseAsync(_factory, courseType: 0);

        var response = await (await _staff.Value).DeleteAsync($"api/CourseCategories/{data.CourseCategoryId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CourseCategory_reorder_of_unknown_id_is_404()
    {
        var response = await (await _staff.Value).PutAsJsonAsync("api/CourseCategories/999999/reorder", new { newOrder = 1 });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task MajorMaster_delete_in_use_is_409_and_bad_status_is_400()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var client = await _staff.Value;
        var masterId = _factory.WithDb(db => db.CourseCategories.Find(data.CourseCategoryId)!.MajorMasterId);

        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"api/MajorMasters/{masterId}")).StatusCode);

        var badStatus = await client.PostAsJsonAsync("api/MajorMasters", new { nameTh = "x", status = "MAYBE" });
        Assert.Equal(HttpStatusCode.BadRequest, badStatus.StatusCode);
        Assert.Contains("ACTIVE", await MessageOf(badStatus));
    }

    [Fact]
    public async Task ShortCourseTransfer_errors_keep_their_status_codes()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var client = await _staff.Value;
        var regular = await data.AddCourseAsync(_factory, courseType: 0);
        var shortCourse = await data.AddCourseAsync(_factory, courseType: 1);

        // Source is not a short course -> ArgumentException -> 400
        var invalid = await client.PostAsJsonAsync("api/ShortCourseTransfers",
            new { sourceCourseId = regular, targetCourseId = regular, transferCredits = 3 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Contains("ระยะสั้น", await MessageOf(invalid));

        // Valid, then duplicate -> BusinessRuleException -> 409
        var body = new { sourceCourseId = shortCourse, targetCourseId = regular, transferCredits = 3 };
        var first = await client.PostAsJsonAsync("api/ShortCourseTransfers", body);
        Assert.True(first.IsSuccessStatusCode, await first.Content.ReadAsStringAsync());
        var duplicate = await client.PostAsJsonAsync("api/ShortCourseTransfers", body);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Contains("มีอยู่แล้ว", await MessageOf(duplicate));
    }

    [Fact]
    public async Task Report_structure_pdf_for_unknown_major_keeps_its_message()
    {
        var response = await (await _staff.Value).GetAsync("api/reports/majors/999999/structure/pdf");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("ไม่พบสาขาวิชาที่ต้องการสร้างรายงาน", await MessageOf(response));
    }
}
