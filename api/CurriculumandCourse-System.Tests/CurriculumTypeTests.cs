using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Curriculum;
using CurriculumandCourse_System.Tests.Infrastructure;

namespace CurriculumandCourse_System.Tests;

/// <summary>A curriculum is either new (NEW) or revised (REVISED).</summary>
public class CurriculumTypeTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly Lazy<Task<HttpClient>> _staff;

    public CurriculumTypeTests(ApiFactory factory)
    {
        _factory = factory;
        _staff = new Lazy<Task<HttpClient>>(async () =>
        {
            var name = $"staff-{Guid.NewGuid():N}"[..20];
            await _factory.CreateUserAsync(name, AppRoles.Staff);
            return await _factory.CreateClientForAsync(name);
        });
    }

    private static object Body(string curriculumType) => new
    {
        curriculumCode = $"T{Guid.NewGuid():N}"[..12],
        curriculumNameTh = "หลักสูตรทดสอบ",
        curriculumYear = 2569,
        curriculumType,
        startAcademicYear = 2569,
        degreeLevel = "BACHELOR",
        status = "ACTIVE"
    };

    [Fact]
    public async Task Created_and_updated_type_is_saved()
    {
        var client = await _staff.Value;

        var created = await client.PostAsJsonAsync("api/Curriculums", Body("REVISED"));
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var curriculum = (await created.Content.ReadFromJsonAsync<CurriculumDto>())!;
        Assert.Equal("REVISED", curriculum.CurriculumType);

        var update = Body("NEW");
        var updated = await client.PutAsJsonAsync($"api/Curriculums/{curriculum.CurriculumId}", update);
        Assert.True(updated.IsSuccessStatusCode, await updated.Content.ReadAsStringAsync());
        Assert.Equal("NEW", _factory.WithDb(db => db.Curriculums.Find(curriculum.CurriculumId)!.CurriculumType));
    }

    [Fact]
    public async Task Update_without_a_type_keeps_the_current_one()
    {
        var client = await _staff.Value;
        var created = await client.PostAsJsonAsync("api/Curriculums", Body("REVISED"));
        var curriculum = (await created.Content.ReadFromJsonAsync<CurriculumDto>())!;

        // A client that does not know the field yet, such as the older Vue app.
        var updated = await client.PutAsJsonAsync($"api/Curriculums/{curriculum.CurriculumId}", new
        {
            curriculumCode = curriculum.CurriculumCode,
            curriculumNameTh = "หลักสูตรทดสอบ (แก้ไข)",
            curriculumYear = 2569,
            startAcademicYear = 2569,
            degreeLevel = "BACHELOR",
            status = "ACTIVE"
        });

        Assert.True(updated.IsSuccessStatusCode, await updated.Content.ReadAsStringAsync());
        Assert.Equal("REVISED", _factory.WithDb(db => db.Curriculums.Find(curriculum.CurriculumId)!.CurriculumType));
    }

    [Fact]
    public async Task Unknown_type_is_rejected_on_update()
    {
        var client = await _staff.Value;
        var created = await client.PostAsJsonAsync("api/Curriculums", Body("NEW"));
        var curriculum = (await created.Content.ReadFromJsonAsync<CurriculumDto>())!;

        var response = await client.PutAsJsonAsync($"api/Curriculums/{curriculum.CurriculumId}", Body("OLD"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_type_is_rejected()
    {
        var response = await (await _staff.Value).PostAsJsonAsync("api/Curriculums", Body("OLD"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
