using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Tests.Infrastructure;

namespace CurriculumandCourse_System.Tests;

/// <summary>A5: page size/index are clamped and the response echoes what was really used.</summary>
public class PagingTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public PagingTests(ApiFactory factory) => _factory = factory;

    private async Task<(int PageIndex, int PageSize)> PagingOf(string url)
    {
        const string user = "paging-reader";
        if (_factory.WithDb(db => !db.Users.Any(u => u.UserName == user)))
            await _factory.CreateUserAsync(user, AppRoles.User);

        var client = await _factory.CreateClientForAsync(user);
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        return (int.Parse(body!["pageIndex"].ToString()!), int.Parse(body["pageSize"].ToString()!));
    }

    [Theory]
    [InlineData("api/Courses?PageSize=1000000", PagingQueryParams.MaxPageSize)]
    [InlineData("api/Courses?PageSize=0", PagingQueryParams.DefaultPageSize)]
    [InlineData("api/Courses?PageSize=-3", PagingQueryParams.DefaultPageSize)]
    [InlineData("api/Courses?PageSize=100", 100)] // what the mobile app sends
    [InlineData("api/Majors?PageSize=1000", 1000)] // Vue loads majors 1000 at a time; was cut to 100
    [InlineData("api/MajorMasters?PageSize=500", 500)] // was cut to 100
    [InlineData("api/CourseCategories", 100)] // keeps its old default
    public async Task Page_size_is_clamped(string url, int expected)
    {
        var (_, pageSize) = await PagingOf(url);
        Assert.Equal(expected, pageSize);
    }

    [Fact]
    public async Task Negative_page_index_becomes_1()
    {
        var (pageIndex, _) = await PagingOf("api/Courses?PageIndex=-5");
        Assert.Equal(1, pageIndex);
    }
}
