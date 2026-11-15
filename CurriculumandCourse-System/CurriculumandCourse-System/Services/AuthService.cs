using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.Auth;
using CurriculumandCourse_System.Models.DTOs.User;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

namespace CurriculumandCourse_System.Services;

public sealed class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly UserSessionValidator _sessions;
    private readonly UnknownLoginAttemptTracker _unknownLoginAttempts;

    private const string InvalidCredentialsMessage = "ชื่อผู้ใช้/อีเมล หรือรหัสผ่านไม่ถูกต้อง";
    private const string LockedOutMessage = "เข้าสู่ระบบผิดหลายครั้งเกินไป กรุณารอสักครู่แล้วลองใหม่อีกครั้ง";

    private const long MaxProfileImageSize = 5 * 1024 * 1024;
    private const string ProfileImageUrlPrefix = "/uploads/profiles/";
    private static readonly IReadOnlyDictionary<string, string> AllowedProfileImageTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
            [".webp"] = "image/webp"
        };

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        UserSessionValidator sessions,
        UnknownLoginAttemptTracker unknownLoginAttempts)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _environment = environment;
        _sessions = sessions;
        _unknownLoginAttempts = unknownLoginAttempts;
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        Normalize(dto);

        if (string.IsNullOrWhiteSpace(dto.UserNameOrEmail))
            throw new ArgumentException("กรุณากรอกชื่อผู้ใช้หรืออีเมล");

        if (string.IsNullOrWhiteSpace(dto.Password))
            throw new ArgumentException("กรุณากรอกรหัสผ่าน");

        var user = await FindByUserNameOrEmailAsync(dto.UserNameOrEmail);
        if (user is null)
        {
            // Unknown names get the same lockout behaviour as real accounts, so the
            // responses never reveal whether a username exists.
            if (_unknownLoginAttempts.RegisterFailure(dto.UserNameOrEmail))
                throw new UnauthorizedAccessException(LockedOutMessage);
            throw new UnauthorizedAccessException(InvalidCredentialsMessage);
        }

        // A6: count failures and lock the account (IdentityOptions.Lockout in Program.cs).
        var result = await _signInManager.CheckPasswordSignInAsync(
            user,
            dto.Password,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
            throw new UnauthorizedAccessException(LockedOutMessage);

        if (!result.Succeeded)
            throw new UnauthorizedAccessException(InvalidCredentialsMessage);

        // Only someone who knows the password learns that the account is disabled.
        if (!user.IsActive)
            throw new UnauthorizedAccessException("บัญชีนี้ถูกปิดใช้งาน กรุณาติดต่อผู้ดูแลระบบ");

        return await CreateAuthResponseAsync(user, dto.RememberMe);
    }

    public async Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto dto,
        CancellationToken cancellationToken = default)
    {
        Normalize(dto);

        if (string.IsNullOrWhiteSpace(dto.UserName))
            throw new ArgumentException("UserName is required.");

        if (string.IsNullOrWhiteSpace(dto.Email))
            throw new ArgumentException("Email is required.");

        if (string.IsNullOrWhiteSpace(dto.Password))
            throw new ArgumentException("Password is required.");

        if (await _userManager.FindByNameAsync(dto.UserName) is not null)
            throw new InvalidOperationException($"UserName '{dto.UserName}' already exists.");

        if (await _userManager.FindByEmailAsync(dto.Email) is not null)
            throw new InvalidOperationException($"Email '{dto.Email}' already exists.");

        var user = new ApplicationUser
        {
            UserName = dto.UserName,
            Email = dto.Email,
            FullName = NullIfWhiteSpace(dto.FullName),
            PhoneNumber = NullIfWhiteSpace(dto.PhoneNumber),
            EmailConfirmed = true,
            LockoutEnabled = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, dto.Password);
        ThrowIfFailed(createResult);

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.User);
        ThrowIfFailed(roleResult);

        return await CreateAuthResponseAsync(user, rememberMe: false);
    }

    public async Task<UserDto?> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        var user = await _userManager.FindByIdAsync(userId);
        return user is null ? null : await MapToDtoAsync(user);
    }

    public async Task<UserDto?> UpdateCurrentUserAsync(
        ClaimsPrincipal principal,
        UpdateMyProfileDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return null;

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return null;

        var email = dto.Email?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("กรุณากรอกอีเมล");

        var userWithEmail = await _userManager.FindByEmailAsync(email);
        if (userWithEmail is not null && userWithEmail.Id != user.Id)
            throw new InvalidOperationException("อีเมลนี้ถูกใช้งานโดยบัญชีอื่นแล้ว");

        user.Email = email;
        user.EmailConfirmed = true;
        user.FullName = NullIfWhiteSpace(dto.FullName);
        user.PhoneNumber = NullIfWhiteSpace(dto.PhoneNumber);
        user.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _userManager.UpdateAsync(user);
        ThrowIfFailed(updateResult);

        return await MapToDtoAsync(user);
    }

    public async Task ChangePasswordAsync(
        ClaimsPrincipal principal,
        ChangeMyPasswordDto dto,
        CancellationToken cancellationToken = default)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("ไม่พบข้อมูลผู้ใช้งานปัจจุบัน");

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            throw new UnauthorizedAccessException("ไม่พบข้อมูลผู้ใช้งานปัจจุบัน");

        if (string.IsNullOrWhiteSpace(dto.CurrentPassword))
            throw new ArgumentException("กรุณากรอกรหัสผ่านปัจจุบัน");

        if (string.IsNullOrWhiteSpace(dto.NewPassword))
            throw new ArgumentException("กรุณากรอกรหัสผ่านใหม่");

        if (dto.CurrentPassword == dto.NewPassword)
            throw new ArgumentException("รหัสผ่านใหม่ต้องไม่ซ้ำกับรหัสผ่านปัจจุบัน");

        var result = await _userManager.ChangePasswordAsync(
            user,
            dto.CurrentPassword,
            dto.NewPassword);

        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code == "PasswordMismatch"))
                throw new ArgumentException("รหัสผ่านปัจจุบันไม่ถูกต้อง");

            var message = string.Join(", ", result.Errors.Select(error => error.Description));
            throw new InvalidOperationException(message);
        }

        user.UpdatedAt = DateTime.UtcNow;
        var updateResult = await _userManager.UpdateAsync(user);
        ThrowIfFailed(updateResult);

        // ChangePasswordAsync already rotated the security stamp, so every token issued
        // before this point (including the caller's) is now rejected. Drop the cache so it
        // takes effect on the next request.
        _sessions.Invalidate(user.Id);
    }

    public async Task<string?> UploadProfileImageAsync(
        ClaimsPrincipal principal,
        IFormFile? image,
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentApplicationUserAsync(principal);
        if (user is null)
            return null;

        ValidateProfileImage(image);

        var extension = Path.GetExtension(image!.FileName).ToLowerInvariant();
        var directory = GetProfileImageDirectory();
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(directory, fileName);
        var profileImageUrl = ProfileImageUrlPrefix + fileName;
        var previousProfileImageUrl = user.ProfileImageUrl;

        try
        {
            await using (var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                await image.CopyToAsync(stream, cancellationToken);
            }

            user.ProfileImageUrl = profileImageUrl;
            user.UpdatedAt = DateTime.UtcNow;

            var updateResult = await _userManager.UpdateAsync(user);
            ThrowIfFailed(updateResult);
        }
        catch
        {
            DeleteFileIfExists(filePath);
            throw;
        }

        DeleteProfileImageFile(previousProfileImageUrl);
        return profileImageUrl;
    }

    public async Task<bool> DeleteProfileImageAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var user = await GetCurrentApplicationUserAsync(principal);
        if (user is null)
            return false;

        var previousProfileImageUrl = user.ProfileImageUrl;
        user.ProfileImageUrl = null;
        user.UpdatedAt = DateTime.UtcNow;

        var updateResult = await _userManager.UpdateAsync(user);
        ThrowIfFailed(updateResult);

        DeleteProfileImageFile(previousProfileImageUrl);
        return true;
    }

    private async Task<ApplicationUser?> FindByUserNameOrEmailAsync(string value)
    {
        var user = value.Contains('@')
            ? await _userManager.FindByEmailAsync(value)
            : await _userManager.FindByNameAsync(value);

        return user;
    }

    private async Task<AuthResponseDto> CreateAuthResponseAsync(
        ApplicationUser user,
        bool rememberMe)
    {
        // Accounts created outside UserManager may have no stamp yet; tokens need one.
        if (string.IsNullOrEmpty(user.SecurityStamp))
            ThrowIfFailed(await _userManager.UpdateSecurityStampAsync(user));

        var roles = await _userManager.GetRolesAsync(user);
        var expiresAt = rememberMe
            ? DateTime.UtcNow.AddDays(GetRememberMeDays())
            : DateTime.UtcNow.AddHours(GetSessionHours());

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new("fullName", user.FullName ?? string.Empty),
            new(UserSessionValidator.SecurityStampClaimType, user.SecurityStamp!),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(GetJwtKey()));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResponseDto
        {
            Token = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAt = expiresAt,
            User = await MapToDtoAsync(user)
        };
    }

    private async Task<UserDto> MapToDtoAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);

        return new UserDto
        {
            Id = user.Id,
            UserName = user.UserName,
            Email = user.Email,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            ProfileImageUrl = user.ProfileImageUrl,
            EmailConfirmed = user.EmailConfirmed,
            IsActive = !IsUserLocked(user),
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            Roles = roles.ToList()
        };
    }

    private string GetJwtKey()
    {
        var key = _configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("Jwt:Key is missing in appsettings.json.");

        return key;
    }

    private int GetRememberMeDays()
    {
        var value = _configuration["Jwt:RememberMeDays"];
        return int.TryParse(value, out var days) && days > 0
            ? days
            : 7;
    }

    private int GetSessionHours()
    {
        var value = _configuration["Jwt:SessionHours"];
        return int.TryParse(value, out var hours) && hours > 0
            ? hours
            : 8;
    }

    private static bool IsUserLocked(ApplicationUser user)
    {
        if (!user.IsActive)
            return true;

        return user.LockoutEnd.HasValue &&
               user.LockoutEnd.Value > DateTimeOffset.UtcNow;
    }

    private static void Normalize(LoginRequestDto dto)
    {
        dto.UserNameOrEmail = dto.UserNameOrEmail?.Trim() ?? string.Empty;
    }

    private static void Normalize(RegisterRequestDto dto)
    {
        dto.UserName = dto.UserName?.Trim() ?? string.Empty;
        dto.Email = dto.Email?.Trim() ?? string.Empty;
        dto.FullName = NullIfWhiteSpace(dto.FullName);
        dto.PhoneNumber = NullIfWhiteSpace(dto.PhoneNumber);
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private async Task<ApplicationUser?> GetCurrentApplicationUserAsync(ClaimsPrincipal principal)
    {
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrWhiteSpace(userId)
            ? null
            : await _userManager.FindByIdAsync(userId);
    }

    private static void ValidateProfileImage(IFormFile? image)
    {
        if (image is null || image.Length == 0)
            throw new ArgumentException("A non-empty image file is required.");

        if (image.Length > MaxProfileImageSize)
            throw new ArgumentException("Profile image size must not exceed 5 MB.");

        var extension = Path.GetExtension(image.FileName);
        if (!AllowedProfileImageTypes.TryGetValue(extension, out var expectedContentType) ||
            !string.Equals(image.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Only JPG, PNG, and WEBP image files are supported.");
        }
    }

    private string GetProfileImageDirectory()
    {
        var webRootPath = string.IsNullOrWhiteSpace(_environment.WebRootPath)
            ? Path.Combine(_environment.ContentRootPath, "wwwroot")
            : _environment.WebRootPath;

        return Path.Combine(webRootPath, "uploads", "profiles");
    }

    private void DeleteProfileImageFile(string? profileImageUrl)
    {
        if (string.IsNullOrWhiteSpace(profileImageUrl) ||
            !profileImageUrl.StartsWith(ProfileImageUrlPrefix, StringComparison.Ordinal))
            return;

        var fileName = Path.GetFileName(profileImageUrl);
        if (string.IsNullOrWhiteSpace(fileName) ||
            !string.Equals(profileImageUrl, ProfileImageUrlPrefix + fileName, StringComparison.Ordinal))
            return;

        try
        {
            DeleteFileIfExists(Path.Combine(GetProfileImageDirectory(), fileName));
        }
        catch (IOException)
        {
            // The database has already been updated. A stale file can be cleaned up later.
        }
        catch (UnauthorizedAccessException)
        {
            // The database has already been updated. A stale file can be cleaned up later.
        }
    }

    private static void DeleteFileIfExists(string filePath)
    {
        if (File.Exists(filePath))
            File.Delete(filePath);
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var message = string.Join(", ", result.Errors.Select(x => x.Description));
        throw new InvalidOperationException(message);
    }
}
