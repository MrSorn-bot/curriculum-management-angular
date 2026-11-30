using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Models.DTOs.SimilarityCheck;
using CurriculumandCourse_System.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CurriculumandCourse_System.Controllers;

[ApiController]
[Route("api/similarity-check")]
[Authorize(Policy = AppPolicies.StaffOnly)]
public sealed class SimilarityCheckController : ControllerBase
{
    private readonly ISimilarityCheckService _service;

    public SimilarityCheckController(ISimilarityCheckService service) => _service = service;

    [HttpPost("courses")]
    public async Task<ActionResult<IReadOnlyList<SimilarityCheckResultDto>>> CheckCourses(
        CourseSimilarityCheckRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.CheckCoursesAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPost("curriculums")]
    public async Task<ActionResult<IReadOnlyList<SimilarityCheckResultDto>>> CheckCurriculums(
        CurriculumSimilarityCheckRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.CheckCurriculumsAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpPost("majors")]
    public async Task<ActionResult<IReadOnlyList<SimilarityCheckResultDto>>> CheckMajors(
        MajorSimilarityCheckRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.CheckMajorsAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }
}
