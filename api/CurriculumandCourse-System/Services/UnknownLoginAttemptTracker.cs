using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CurriculumandCourse_System.Services;

/// <summary>
/// Counts failed logins for user names that do not exist, using the same limits as Identity's
/// account lockout. Without it, only real accounts would ever answer "locked out", which would
/// let anyone discover which user names exist.
/// </summary>
public sealed class UnknownLoginAttemptTracker
{
    private readonly IMemoryCache _cache;
    private readonly LockoutOptions _lockout;

    public UnknownLoginAttemptTracker(IMemoryCache cache, IOptions<IdentityOptions> identityOptions)
    {
        _cache = cache;
        _lockout = identityOptions.Value.Lockout;
    }

    /// <summary>Records one failure; returns true when the name is now (or already) locked out.</summary>
    public bool RegisterFailure(string userNameOrEmail)
    {
        var key = "unknown-login:" + userNameOrEmail.Trim().ToUpperInvariant();
        var counter = _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = _lockout.DefaultLockoutTimeSpan;
            return new Counter();
        })!;

        // Identity reports "locked out" on the failure that reaches the limit; match that.
        return Interlocked.Increment(ref counter.Value) >= _lockout.MaxFailedAccessAttempts;
    }

    private sealed class Counter
    {
        public int Value;
    }
}
