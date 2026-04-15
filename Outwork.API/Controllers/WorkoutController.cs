using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Outwork.API.DTOs.Workout;
using Outwork.API.Services;

namespace Outwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class WorkoutController : ControllerBase
{
    private readonly WorkoutService _service;
    public WorkoutController(WorkoutService service) => _service = service;

    [HttpPost("generate")]
    [EnableRateLimiting("ai-generate")]
    public async Task<ActionResult<WorkoutResponse>> Generate([FromBody] GenerateRequest? request, CancellationToken ct)
        => Ok(await _service.GenerateAsync(UserId, request?.Message, request?.BasePlanId, ct));

    [HttpGet]
    public async Task<ActionResult<List<WorkoutSummaryResponse>>> GetHistory(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await _service.GetHistoryAsync(UserId, page, pageSize, ct));

    [HttpGet("stats")]
    public async Task<ActionResult<WorkoutStatsResponse>> GetStats(CancellationToken ct)
        => Ok(await _service.GetStatsAsync(UserId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WorkoutResponse>> GetById(Guid id, CancellationToken ct)
        => Ok(await _service.GetByIdAsync(UserId, id, ct));

    [HttpPatch("{id:guid}/feedback")]
    public async Task<IActionResult> SetFeedback(Guid id, FeedbackRequest request, CancellationToken ct)
    {
        await _service.SetFeedbackAsync(UserId, id, request, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _service.DeleteAsync(UserId, id, ct);
        return NoContent();
    }

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
