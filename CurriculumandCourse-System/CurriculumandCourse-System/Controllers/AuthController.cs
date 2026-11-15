using CurriculumandCourse_System.Models.DTOs.Auth;
using CurriculumandCourse_System.Models.DTOs.User;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _service;
    private readonly IConfiguration _configuration;

    public AuthController(IAuthService service, IConfiguration configuration)
    {
        _service = service;
        _configuration = configuration;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Login(
        [FromBody] LoginRequestDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.LoginAsync(dto, cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponseDto>> Register(
        [FromBody] RegisterRequestDto dto,
        CancellationToken cancellationToken)
    {
        // A7: self sign-up gives read access to all data, so it is off unless enabled in config.
        if (!_configuration.GetValue("Auth:AllowSelfRegistration", false))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                message = "ระบบไม่เปิดให้สมัครสมาชิกด้วยตนเอง กรุณาติดต่อผู้ดูแลระบบเพื่อขอบัญชีผู้ใช้"
            });
        }

        try
        {
            var result = await _service.RegisterAsync(dto, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> Me(
        CancellationToken cancellationToken)
    {
        var user = await _service.GetCurrentUserAsync(User, cancellationToken);
        return user is null ? Unauthorized() : Ok(user);
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<ActionResult<UserDto>> UpdateMe(
        [FromBody] UpdateMyProfileDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var user = await _service.UpdateCurrentUserAsync(User, dto, cancellationToken);
            return user is null ? Unauthorized() : Ok(user);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("me/password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangeMyPasswordDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            await _service.ChangePasswordAsync(User, dto, cancellationToken);
            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("me/image")]
    [Authorize]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadProfileImage(
        [FromForm] UploadProfileImageDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var profileImageUrl = await _service.UploadProfileImageAsync(User, dto.Image, cancellationToken);
            return profileImageUrl is null
                ? Unauthorized()
                : Ok(new { message = "Profile image uploaded successfully.", profileImageUrl });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (IOException)
        {
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Unable to save the profile image." });
        }
    }

    [HttpDelete("me/image")]
    [Authorize]
    public async Task<IActionResult> DeleteProfileImage(CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteProfileImageAsync(User, cancellationToken);
        return deleted
            ? Ok(new { message = "Profile image deleted successfully." })
            : Unauthorized();
    }
}
