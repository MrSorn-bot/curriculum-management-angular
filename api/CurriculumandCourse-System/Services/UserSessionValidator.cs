using System.Security.Claims;
using CurriculumManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;

namespace CurriculumandCourse_System.Services;

/// <summary>
/// Checks on every authenticated request that the user behind a JWT still exists, is active,
/// is not locked out and still has the security stamp the token was issued with.
/// Results are cached briefly so each request does not hit the database; anything that changes
/// a user's access (role, status, password) must call <see cref="Invalidate"/>.
/// </summary>
public sealed class UserSessionValidator
{
    public const string SecurityStampClaimType = "AspNet.Identity.SecurityStamp";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMemoryCache _cache;

    public UserSessionValidator(UserManager<ApplicationUser> userManager, IMemoryCache cache)
    {
        _userManager = userManager;
        _cache = cache;
    }

    /// <returns>null when the session is valid, otherwise the reason it was rejected.</returns>
    public async Task<string?> ValidateAsync(ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var tokenStamp = principal.FindFirstValue(SecurityStampClaimType);

        if (string.IsNullOrWhiteSpace(userId))
            return "token has no user id";

        // Tokens issued before this check existed carry no stamp; they must log in again.
        if (string.IsNullOrWhiteSpace(tokenStamp))
            return "token has no security stamp";

        var snapshot = await _cache.GetOrCreateAsync(CacheKey(userId), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            var user = await _userManager.FindByIdAsync(userId);
            return user is null
                ? null
                : new UserSnapshot(user.IsActive, user.LockoutEnd, user.SecurityStamp);
        });

        if (snapshot is null)
            return "user not found";
        if (!snapshot.IsActive)
            return "user is inactive";
        if (snapshot.LockoutEnd is { } end && end > DateTimeOffset.UtcNow)
            return "user is locked out";
        if (!string.Equals(snapshot.SecurityStamp, tokenStamp, StringComparison.Ordinal))
            return "security stamp changed";

        return null;
    }

    /// <summary>Drops the cached state so the next request sees the latest user data.</summary>
    public void Invalidate(string userId) => _cache.Remove(CacheKey(userId));

    /// <summary>Revokes every token already issued to the user and clears the cache.</summary>
    public async Task RevokeTokensAsync(ApplicationUser user)
    {
        var result = await _userManager.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));

        Invalidate(user.Id);
    }

    private static string CacheKey(string userId) => $"user-session:{userId}";

    private sealed record UserSnapshot(bool IsActive, DateTimeOffset? LockoutEnd, string? SecurityStamp);
}
