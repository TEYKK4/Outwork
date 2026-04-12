using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Outwork.API.DTOs.Profile;
using Outwork.API.Services;

namespace Outwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly ProfileService _service;
    public ProfileController(ProfileService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<ProfileResponse>> Get(CancellationToken ct)
        => Ok(await _service.GetAsync(UserId, ct));

    [HttpPut]
    public async Task<ActionResult<ProfileResponse>> CreateOrUpdate(ProfileRequest request, CancellationToken ct)
        => Ok(await _service.CreateOrUpdateAsync(UserId, request, ct));

    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
