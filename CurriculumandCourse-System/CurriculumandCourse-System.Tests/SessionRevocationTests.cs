using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Tests.Infrastructure;
using Microsoft.IdentityModel.Tokens;

namespace CurriculumandCourse_System.Tests;

/// <summary>A1: a token must stop working as soon as the user loses access.</summary>
public class SessionRevocationTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public SessionRevocationTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task Deactivated_user_gets_401_on_next_request()
    {
        await _factory.CreateUserAsync("rev-admin1", AppRoles.Admin);
        var victim = await _factory.CreateUserAsync("rev-user1", AppRoles.User);
        var admin = await _factory.CreateClientForAsync("rev-admin1");
        var user = await _factory.CreateClientForAsync("rev-user1");

        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("api/Auth/me")).StatusCode);

        var deactivate = await admin.PutAsJsonAsync($"api/Users/{victim.Id}/status", new { isActive = false });
        Assert.True(deactivate.IsSuccessStatusCode, await deactivate.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("api/Auth/me")).StatusCode);
    }

    [Fact]
    public async Task Role_change_revokes_existing_token()
    {
        await _factory.CreateUserAsync("rev-admin2", AppRoles.Admin);
        var victim = await _factory.CreateUserAsync("rev-user2", AppRoles.Staff);
        var admin = await _factory.CreateClientForAsync("rev-admin2");
        var user = await _factory.CreateClientForAsync("rev-user2");

        var change = await admin.PutAsJsonAsync($"api/Users/{victim.Id}/role", new { role = AppRoles.User });
        Assert.True(change.IsSuccessStatusCode, await change.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("api/Auth/me")).StatusCode);

        // A fresh login works and carries the new role.
        var relogged = await _factory.CreateClientForAsync("rev-user2");
        Assert.Equal(HttpStatusCode.OK, (await relogged.GetAsync("api/Auth/me")).StatusCode);
    }

    [Fact]
    public async Task Password_change_revokes_existing_token()
    {
        await _factory.CreateUserAsync("rev-user3", AppRoles.User);
        var user = await _factory.CreateClientForAsync("rev-user3");

        var change = await user.PutAsJsonAsync("api/Auth/me/password", new
        {
            currentPassword = ApiFactory.TestPassword,
            newPassword = "Changed#Pass5678"
        });
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await user.GetAsync("api/Auth/me")).StatusCode);
    }

    [Fact]
    public async Task Token_without_security_stamp_is_rejected()
    {
        var victim = await _factory.CreateUserAsync("rev-user4", AppRoles.User);

        // Same shape as tokens issued before this fix: valid signature, no stamp claim.
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            "integration-tests-signing-key-0123456789-abcdefghijklmnop"));
        var legacy = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: "CurriculumTests",
            audience: "CurriculumTests",
            claims: [new Claim(ClaimTypes.NameIdentifier, victim.Id), new Claim(ClaimTypes.Role, AppRoles.User)],
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", legacy);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("api/Auth/me")).StatusCode);
    }
}
