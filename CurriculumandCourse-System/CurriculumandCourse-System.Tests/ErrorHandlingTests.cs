using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CurriculumandCourse_System.Tests;

/// <summary>Only registered in tests; lets the global exception handler be exercised end to end.</summary>
[ApiController]
[Route("api/test-throw")]
public sealed class ThrowingTestController : ControllerBase
{
    [HttpGet("internal")]
    public IActionResult Internal() =>
        throw new InvalidOperationException("Connection string 'secret-server' is broken");

    [HttpGet("rule")]
    public IActionResult Rule() => throw new BusinessRuleException("ข้อมูลซ้ำ");
}

/// <summary>A12 (Thai messages) and A13 (internal errors are 500 and hidden).</summary>
public class ErrorHandlingTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ErrorHandlingTests(ApiFactory factory) => _factory = factory;

    private HttpClient ClientWithThrowingController() =>
        _factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ThrowingTestController).Assembly)))
            .CreateClient();

    private static async Task<string> MessageOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Dictionary<string, object>>())!["message"].ToString()!;

    [Fact]
    public async Task Internal_InvalidOperationException_is_500_and_hides_details()
    {
        var response = await ClientWithThrowingController().GetAsync("api/test-throw/internal");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret-server", text);
        Assert.Contains("ข้อผิดพลาดภายในระบบ", await MessageOf(response));
    }

    [Fact]
    public async Task BusinessRuleException_is_409_with_its_message()
    {
        var response = await ClientWithThrowingController().GetAsync("api/test-throw/rule");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("ข้อมูลซ้ำ", await MessageOf(response));
    }

    [Fact]
    public async Task Service_validation_messages_are_Thai()
    {
        await _factory.CreateUserAsync("err-staff", AppRoles.Staff);
        var client = await _factory.CreateClientForAsync("err-staff");

        var response = await client.PostAsJsonAsync("api/Courses", new { courseCategoryId = 1, courseNameTh = "", courseCode = "X1" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Matches("[฀-๿]", await MessageOf(response));
    }

    [Fact]
    public async Task Model_validation_keeps_problem_details_and_adds_a_Thai_message()
    {
        await _factory.CreateUserAsync("err-model", AppRoles.User);
        var client = await _factory.CreateClientForAsync("err-model");

        var response = await client.PutAsJsonAsync("api/Auth/me/password", new
        {
            currentPassword = ApiFactory.TestPassword,
            newPassword = "short"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.True(body!.ContainsKey("errors"), "the existing ProblemDetails 'errors' field must stay");
        Assert.Contains("ข้อมูลที่ส่งมาไม่ถูกต้อง", body["message"].ToString());
        Assert.Contains("NewPassword", body["message"].ToString());
    }

    [Fact]
    public async Task Identity_password_rules_are_Thai()
    {
        await _factory.CreateUserAsync("err-pw", AppRoles.User);
        var client = await _factory.CreateClientForAsync("err-pw");

        // Long enough for the DTO, but breaks Identity's digit/upper-case/symbol rules.
        var response = await client.PutAsJsonAsync("api/Auth/me/password", new
        {
            currentPassword = ApiFactory.TestPassword,
            newPassword = "abcdefgh"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("รหัสผ่านต้อง", await MessageOf(response));
    }
}
