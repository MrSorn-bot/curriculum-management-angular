using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Data;
using CurriculumandCourse_System.Models.DTOs.Common;
using CurriculumandCourse_System.Models.DTOs.User;
using CurriculumandCourse_System.Services.Interfaces;
using CurriculumManagement.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CurriculumandCourse_System.Services;

public sealed class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserSessionValidator _sessions;
    private readonly ApplicationDbContext _db;

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        UserSessionValidator sessions,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _sessions = sessions;
        _db = db;
    }

    public async Task<PagedResult<UserDto>> GetAllAsync(
        UserQueryParams query,
        CancellationToken cancellationToken = default)
    {
        Normalize(query);

        var pageIndex = query.PageIndex < 1 ? 1 : query.PageIndex;
        var pageSize = query.PageSize < 1 ? 20 : query.PageSize;

        var usersQuery = _userManager.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            usersQuery = usersQuery.Where(x =>
                (x.UserName != null && x.UserName.Contains(query.Search)) ||
                (x.Email != null && x.Email.Contains(query.Search)) ||
                (x.FullName != null && x.FullName.Contains(query.Search)) ||
                (x.PhoneNumber != null && x.PhoneNumber.Contains(query.Search)));
        }

        if (query.IsActive.HasValue)
        {
            usersQuery = usersQuery.Where(x => x.IsActive == query.IsActive.Value);
        }

        usersQuery = query.Sort?.ToLowerInvariant() switch
        {
            "email" => usersQuery.OrderBy(x => x.Email),
            "emaildesc" => usersQuery.OrderByDescending(x => x.Email),
            "fullname" => usersQuery.OrderBy(x => x.FullName),
            "fullnamedesc" => usersQuery.OrderByDescending(x => x.FullName),
            "createddesc" => usersQuery.OrderByDescending(x => x.CreatedAt),
            "usernamedesc" => usersQuery.OrderByDescending(x => x.UserName),
            _ => usersQuery.OrderBy(x => x.UserName)
        };

        var filteredUsers = await usersQuery.ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleFiltered = new List<ApplicationUser>();

            foreach (var user in filteredUsers)
            {
                if (await _userManager.IsInRoleAsync(user, query.Role))
                    roleFiltered.Add(user);
            }

            filteredUsers = roleFiltered;
        }

        var totalCount = filteredUsers.Count;
        var pageUsers = filteredUsers
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var data = new List<UserDto>();
        foreach (var user in pageUsers)
        {
            data.Add(await MapToDtoAsync(user));
        }

        return new PagedResult<UserDto>
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            Data = data
        };
    }

    public async Task<UserDto?> GetByIdAsync(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var user = await _userManager.FindByIdAsync(id);
        return user is null ? null : await MapToDtoAsync(user);
    }

    public async Task<UserDto> CreateAsync(
        CreateUserDto dto,
        CancellationToken cancellationToken = default)
    {
        Normalize(dto);
        ValidateCreateDto(dto);
        await EnsureRoleExistsAsync(dto.Role);

        if (await _userManager.FindByNameAsync(dto.UserName) is not null)
            throw new BusinessRuleException($"ชื่อผู้ใช้ '{dto.UserName}' ถูกใช้งานแล้ว");

        if (await _userManager.FindByEmailAsync(dto.Email) is not null)
            throw new BusinessRuleException($"อีเมล '{dto.Email}' ถูกใช้งานแล้ว");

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

        ThrowIfFailed(await _userManager.CreateAsync(user, dto.Password));
        ThrowIfFailed(await _userManager.AddToRoleAsync(user, dto.Role));

        return await MapToDtoAsync(user);
    }

    public async Task<UserDto?> UpdateRoleAsync(
        string id,
        UpdateUserRoleDto dto,
        string? actingUserId,
        CancellationToken cancellationToken = default)
    {
        dto.Role = dto.Role?.Trim() ?? string.Empty;
        await EnsureRoleExistsAsync(dto.Role);

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
            return null;

        if (dto.Role != AppRoles.Admin)
        {
            EnsureNotSelf(user, actingUserId, "ไม่สามารถลดสิทธิ์ผู้ดูแลระบบของบัญชีตัวเองได้");
            await EnsureNotLastActiveAdminAsync(user);
        }

        // Remove + add must succeed together, or the user could be left with no role at all.
        // UserManager shares this scoped DbContext, so its saves join the transaction.
        await using (var transaction = await _db.Database.BeginTransactionAsync(cancellationToken))
        {
            var oldRoles = await _userManager.GetRolesAsync(user);
            if (oldRoles.Count > 0)
                ThrowIfFailed(await _userManager.RemoveFromRolesAsync(user, oldRoles));

            ThrowIfFailed(await _userManager.AddToRoleAsync(user, dto.Role));
            user.UpdatedAt = DateTime.UtcNow;
            ThrowIfFailed(await _userManager.UpdateAsync(user));

            // Old tokens still carry the old role claims; force a fresh login.
            await _sessions.RevokeTokensAsync(user);

            await transaction.CommitAsync(cancellationToken);
        }

        // A request between the cache clear and the commit could have cached the old stamp.
        _sessions.Invalidate(user.Id);

        return await MapToDtoAsync(user);
    }

    public async Task<UserDto?> UpdateStatusAsync(
        string id,
        UpdateUserStatusDto dto,
        string? actingUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
            return null;

        if (!dto.IsActive)
        {
            EnsureNotSelf(user, actingUserId, "ไม่สามารถปิดใช้งานบัญชีของตัวเองได้");
            await EnsureNotLastActiveAdminAsync(user);
        }

        var wasActive = user.IsActive;
        user.IsActive = dto.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        ThrowIfFailed(await _userManager.UpdateAsync(user));

        if (wasActive && !dto.IsActive)
            await _sessions.RevokeTokensAsync(user);
        else
            _sessions.Invalidate(user.Id);

        return await MapToDtoAsync(user);
    }

    public async Task<bool> DeleteAsync(
        string id,
        string? actingUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
            return false;

        EnsureNotSelf(user, actingUserId, "ไม่สามารถลบบัญชีของตัวเองได้");
        await EnsureNotLastActiveAdminAsync(user);

        ThrowIfFailed(await _userManager.DeleteAsync(user));
        _sessions.Invalidate(user.Id);
        return true;
    }

    private static void EnsureNotSelf(ApplicationUser target, string? actingUserId, string message)
    {
        if (!string.IsNullOrEmpty(actingUserId) && string.Equals(target.Id, actingUserId, StringComparison.Ordinal))
            throw new BusinessRuleException(message);
    }

    /// <summary>
    /// The system must always keep at least one active Admin; otherwise nobody can manage users
    /// (recovery would need SeedAdmin in config and a restart).
    /// </summary>
    private async Task EnsureNotLastActiveAdminAsync(ApplicationUser target)
    {
        if (!target.IsActive || !await _userManager.IsInRoleAsync(target, AppRoles.Admin))
            return;

        var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
        if (!admins.Any(admin => admin.IsActive && admin.Id != target.Id))
            throw new BusinessRuleException(
                "ไม่สามารถดำเนินการได้ เพราะระบบต้องมีผู้ดูแลระบบ (Admin) ที่ใช้งานอยู่อย่างน้อย 1 คน");
    }

    private async Task EnsureRoleExistsAsync(string role)
    {
        if (string.IsNullOrWhiteSpace(role))
            throw new ArgumentException("กรุณาระบุบทบาทผู้ใช้");

        if (!AppRoles.All.Contains(role))
        {
            throw new ArgumentException(
                $"บทบาทผู้ใช้ต้องเป็นหนึ่งใน: {string.Join(", ", AppRoles.All)}.");
        }

        if (!await _roleManager.RoleExistsAsync(role))
            throw new InvalidOperationException($"Role '{role}' does not exist. Please seed roles first.");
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
            EmailConfirmed = user.EmailConfirmed,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            Roles = roles.ToList()
        };
    }

    private static void ValidateCreateDto(CreateUserDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.UserName))
            throw new ArgumentException("กรุณากรอกชื่อผู้ใช้");

        if (string.IsNullOrWhiteSpace(dto.Email))
            throw new ArgumentException("กรุณากรอกอีเมล");

        if (string.IsNullOrWhiteSpace(dto.Password))
            throw new ArgumentException("กรุณากรอกรหัสผ่าน");

        if (string.IsNullOrWhiteSpace(dto.Role))
            throw new ArgumentException("กรุณาระบุบทบาทผู้ใช้");
    }

    private static void Normalize(UserQueryParams query)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
            query.Search = query.Search.Trim();

        if (!string.IsNullOrWhiteSpace(query.Role))
            query.Role = query.Role.Trim();

        if (!string.IsNullOrWhiteSpace(query.Sort))
            query.Sort = query.Sort.Trim();
    }

    private static void Normalize(CreateUserDto dto)
    {
        dto.UserName = dto.UserName?.Trim() ?? string.Empty;
        dto.Email = dto.Email?.Trim() ?? string.Empty;
        dto.FullName = NullIfWhiteSpace(dto.FullName);
        dto.PhoneNumber = NullIfWhiteSpace(dto.PhoneNumber);
        dto.Role = dto.Role?.Trim() ?? AppRoles.User;
    }

    private static string? NullIfWhiteSpace(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var message = string.Join(", ", result.Errors.Select(x => x.Description));
        throw new BusinessRuleException(message);
    }
}
