using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Tests.Infrastructure;

namespace CurriculumandCourse_System.Tests;

/// <summary>A6: account lockout without revealing which user names exist.</summary>
public class LoginSecurityTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public LoginSecurityTests(ApiFactory factory) => _factory = factory;

    private async Task<(HttpStatusCode Status, string Message)> Login(string name, string password)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "api/Auth/login", new { userNameOrEmail = name, password });
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        return (response.StatusCode, body!["message"]);
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_even_for_the_right_password()
    {
        await _factory.CreateUserAsync("lock-real", AppRoles.User);

        for (var i = 0; i < 5; i++)
            await Login("lock-real", "wrong-password");

        var (status, message) = await Login("lock-real", ApiFactory.TestPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.Contains("ผิดหลายครั้งเกินไป", message);
    }

    [Fact]
    public async Task Unknown_and_real_user_names_get_identical_responses()
    {
        await _factory.CreateUserAsync("lock-known", AppRoles.User);

        for (var attempt = 1; attempt <= 6; attempt++)
        {
            var real = await Login("lock-known", "wrong-password");
            var unknown = await Login("lock-nobody", "wrong-password");

            Assert.Equal(real.Status, unknown.Status);
            Assert.Equal(real.Message, unknown.Message);
        }
    }

    [Fact]
    public async Task Inactive_user_is_told_only_after_a_correct_password()
    {
        await _factory.CreateUserAsync("lock-inactive", AppRoles.User, isActive: false);

        var wrong = await Login("lock-inactive", "wrong-password");
        var right = await Login("lock-inactive", ApiFactory.TestPassword);

        Assert.DoesNotContain("ปิดใช้งาน", wrong.Message);
        Assert.Contains("ปิดใช้งาน", right.Message);
        Assert.Equal(HttpStatusCode.Unauthorized, right.Status);
    }
}

/// <summary>A7: self registration is off by default and can be turned on in config.</summary>
public class RegistrationTests
{
    private static object NewUser(string name) => new
    {
        userName = name, email = $"{name}@test.local", password = "Reg#Pass1234"
    };

    [Fact]
    public async Task Register_is_forbidden_by_default()
    {
        using var factory = new ApiFactory();

        var response = await factory.CreateClient().PostAsJsonAsync("api/Auth/register", NewUser("reg-off"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Contains("ไม่เปิดให้สมัครสมาชิก", body!["message"]);
    }

    [Fact]
    public async Task Register_works_when_enabled_in_config()
    {
        using var factory = new ApiFactory().WithSetting("Auth:AllowSelfRegistration", "true");

        var response = await factory.CreateClient().PostAsJsonAsync("api/Auth/register", NewUser("reg-on"));

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }
}
