using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Tests.Infrastructure;

namespace CurriculumandCourse_System.Tests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Login_then_me_returns_current_user()
    {
        await _factory.CreateUserAsync("auth-me", AppRoles.User);
        var client = await _factory.CreateClientForAsync("auth-me");

        var response = await client.GetAsync("api/Auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.Equal("auth-me", body!["userName"]?.ToString());
    }

    [Fact]
    public async Task Me_without_token_is_401()
    {
        var response = await _factory.CreateClient().GetAsync("api/Auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_with_wrong_password_is_401_with_message()
    {
        await _factory.CreateUserAsync("auth-wrong", AppRoles.User);

        var response = await _factory.CreateClient().PostAsJsonAsync(
            "api/Auth/login",
            new { userNameOrEmail = "auth-wrong", password = "nope" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.False(string.IsNullOrWhiteSpace(body!["message"]));
    }
}
