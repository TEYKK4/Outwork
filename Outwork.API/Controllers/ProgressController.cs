using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Outwork.API.DTOs.Progress;
using Outwork.API.Services;

namespace Outwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProgressController : ControllerBase
{
    private readonly ProgressService _service;
    public ProgressController(ProgressService service) => _service = service;

    [HttpGet("weight")]
    public async Task<ActionResult<List<WeightEntryResponse>>> GetWeightLog(CancellationToken ct)
        => Ok(await _service.GetWeightLogAsync(UserId, ct));

    [HttpPost("weight")]
    public async Task<ActionResult<WeightEntryResponse>> AddWeight(WeightEntryRequest request, CancellationToken ct)
        => Created(string.Empty, await _service.AddWeightEntryAsync(UserId, request, ct));

    [HttpGet("stats")]
    public async Task<ActionResult<ProgressStatsResponse>> GetStats(CancellationToken ct)
        => Ok(await _service.GetStatsAsync(UserId, ct));

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
