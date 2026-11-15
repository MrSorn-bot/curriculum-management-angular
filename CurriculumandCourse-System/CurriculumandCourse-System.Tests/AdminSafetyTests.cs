using System.Net;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.User;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumandCourse_System.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace CurriculumandCourse_System.Tests;

/// <summary>Part B: the system can never lose its last active Admin, and admins cannot lock themselves out.</summary>
public class AdminSafetyTests
{
    private static async Task<string> MessageOf(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Dictionary<string, object>>())!["message"].ToString()!;

    [Fact]
    public async Task Admin_cannot_demote_disable_or_delete_themselves()
    {
        using var factory = new ApiFactory();
        var me = await factory.CreateUserAsync("self-admin", AppRoles.Admin);
        await factory.CreateUserAsync("other-admin", AppRoles.Admin); // so "last admin" is not the reason
        var client = await factory.CreateClientForAsync("self-admin");

        var demote = await client.PutAsJsonAsync($"api/Users/{me.Id}/role", new { role = AppRoles.User });
        var disable = await client.PutAsJsonAsync($"api/Users/{me.Id}/status", new { isActive = false });
        var delete = await client.DeleteAsync($"api/Users/{me.Id}");

        Assert.Equal(HttpStatusCode.Conflict, demote.StatusCode);
        Assert.Contains("ตัวเอง", await MessageOf(demote));
        Assert.Equal(HttpStatusCode.Conflict, disable.StatusCode);
        Assert.Contains("ตัวเอง", await MessageOf(disable));
        Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
        Assert.Contains("ตัวเอง", await MessageOf(delete));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/Auth/me")).StatusCode);
    }

    [Fact]
    public async Task Last_active_admin_is_protected_even_without_an_acting_user()
    {
        // Through the API the caller is always an active admin, so the self-rule fires first.
        // This exercises the second line of defence directly (e.g. future background jobs).
        using var factory = new ApiFactory();
        var lastAdmin = await factory.CreateUserAsync("only-admin", AppRoles.Admin);
        await factory.CreateUserAsync("inactive-admin", AppRoles.Admin, isActive: false); // does not count

        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserService>();

        var demote = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            users.UpdateRoleAsync(lastAdmin.Id, new UpdateUserRoleDto { Role = AppRoles.Staff }, actingUserId: null));
        var disable = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            users.UpdateStatusAsync(lastAdmin.Id, new UpdateUserStatusDto { IsActive = false }, actingUserId: null));
        var delete = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            users.DeleteAsync(lastAdmin.Id, actingUserId: null));

        Assert.All(new[] { demote, disable, delete }, e => Assert.Contains("อย่างน้อย 1 คน", e.Message));
        Assert.True(factory.WithDb(db => db.Users.Single(u => u.Id == lastAdmin.Id).IsActive));
    }

    [Fact]
    public async Task Inactive_admin_can_still_be_deleted()
    {
        using var factory = new ApiFactory();
        await factory.CreateUserAsync("live-admin", AppRoles.Admin);
        var inactive = await factory.CreateUserAsync("stale-admin", AppRoles.Admin, isActive: false);
        var client = await factory.CreateClientForAsync("live-admin");

        var response = await client.DeleteAsync($"api/Users/{inactive.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Demoting_another_admin_is_allowed_while_one_active_admin_remains()
    {
        using var factory = new ApiFactory();
        await factory.CreateUserAsync("keeper-admin", AppRoles.Admin);
        var other = await factory.CreateUserAsync("second-admin", AppRoles.Admin);
        var client = await factory.CreateClientForAsync("keeper-admin");

        var demote = await client.PutAsJsonAsync($"api/Users/{other.Id}/role", new { role = AppRoles.Staff });

        Assert.True(demote.IsSuccessStatusCode, await demote.Content.ReadAsStringAsync());
        var body = await demote.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.Contains(AppRoles.Staff, body!["roles"].ToString());
    }

    [Fact]
    public async Task Disabling_the_only_other_active_admin_leaves_the_actor_and_is_allowed()
    {
        using var factory = new ApiFactory();
        await factory.CreateUserAsync("actor-admin", AppRoles.Admin);
        var other = await factory.CreateUserAsync("target-admin", AppRoles.Admin);
        var client = await factory.CreateClientForAsync("actor-admin");

        var disable = await client.PutAsJsonAsync($"api/Users/{other.Id}/status", new { isActive = false });

        Assert.True(disable.IsSuccessStatusCode, await disable.Content.ReadAsStringAsync());
    }
}

/// <summary>Part B: stored UTC timestamps are returned with a "Z" so clients in UTC+7 show the right time.</summary>
public class UtcTimestampTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public UtcTimestampTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task User_timestamps_are_serialized_as_utc()
    {
        var user = await _factory.CreateUserAsync("tz-admin", AppRoles.Admin);
        var client = await _factory.CreateClientForAsync("tz-admin");

        // Changing the role sets UpdatedAt, so both timestamps are present.
        await _factory.CreateUserAsync("tz-target", AppRoles.User);
        var target = _factory.WithDb(db => db.Users.Single(u => u.UserName == "tz-target"));
        await client.PutAsJsonAsync($"api/Users/{target.Id}/role", new { role = AppRoles.Staff });

        var me = await client.GetFromJsonAsync<Dictionary<string, object>>($"api/Users/{user.Id}");
        var updated = await client.GetFromJsonAsync<Dictionary<string, object>>($"api/Users/{target.Id}");

        Assert.EndsWith("Z", me!["createdAt"].ToString());
        Assert.EndsWith("Z", updated!["updatedAt"].ToString());
    }
}
