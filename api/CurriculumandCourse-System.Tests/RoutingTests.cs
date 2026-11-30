using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Tests.Infrastructure;

namespace CurriculumandCourse_System.Tests;

/// <summary>A8 (unknown API paths) and A9 (HTTPS redirect is opt-in).</summary>
public class RoutingTests
{
    [Theory]
    [InlineData("")]                           // running at the site root
    [InlineData("/cs67/vue/s16/vueproject")]   // running under the production PathBase
    public async Task Unknown_api_path_is_404_json_not_the_spa(string pathBase)
    {
        using var factory = new ApiFactory().WithSetting("App:PathBase", pathBase);

        foreach (var path in new[] { "/api/CourseTransfers", "/api", "/API/nothing/here" })
        {
            var response = await factory.CreateClient().GetAsync(pathBase + path);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
            var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
            Assert.False(string.IsNullOrWhiteSpace(body!["message"]));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("/cs67/vue/s16/vueproject")]
    public async Task Vue_routes_still_get_index_html(string pathBase)
    {
        using var factory = new ApiFactory().WithSetting("App:PathBase", pathBase);

        var response = await factory.CreateClient().GetAsync(pathBase + "/curriculums/12/majors");

        // wwwroot/index.html is a build artifact; when it is present the SPA fallback serves it.
        if (response.StatusCode == HttpStatusCode.NotFound)
            Assert.NotEqual("application/json", response.Content.Headers.ContentType?.MediaType);
        else
            Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Existing_api_routes_still_work()
    {
        using var factory = new ApiFactory();
        var response = await factory.CreateClient().GetAsync("/api/Auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Http_post_is_not_redirected_by_default()
    {
        using var factory = new ApiFactory();
        var client = factory.CreateClient(new() { AllowAutoRedirect = false, BaseAddress = new Uri("http://localhost") });

        var response = await client.PostAsJsonAsync("/api/Auth/login", new { userNameOrEmail = "x", password = "y" });

        Assert.NotEqual(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.PermanentRedirect, response.StatusCode);
    }
}
