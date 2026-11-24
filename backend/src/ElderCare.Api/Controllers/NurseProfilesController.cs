using ElderCare.Application.Common.Constants;
using ElderCare.Application.Features.NurseProfiles;
using ElderCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElderCare.Api.Controllers;

[ApiController]
[Route("api/v1/nurses")]
[Authorize]
public class NurseProfilesController(INurseProfileService profileService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<List<NurseProfileResponse>>> List(
        [FromQuery] bool? onlyAvailable, [FromQuery] string? serviceArea, CancellationToken ct)
    {
        var nurses = await profileService.ListNursesAsync(onlyAvailable, serviceArea, ct);
        return Ok(nurses);
    }

    [HttpGet("{userId:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<NurseProfileResponse>> GetByUserId(Guid userId, CancellationToken ct)
    {
        var nurse = await profileService.GetByUserIdAsync(userId, ct);
        return Ok(nurse);
    }

    [HttpPost("{userId:guid}/profile")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Nurse}")]
    public async Task<ActionResult<NurseProfileResponse>> CreateOrUpdate(
        Guid userId, [FromBody] CreateNurseProfileRequest request, CancellationToken ct)
    {
        var profile = await profileService.CreateOrUpdateProfileAsync(userId, request, ct);
        return Ok(profile);
    }

    [HttpPatch("{userId:guid}/profile")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Nurse}")]
    public async Task<ActionResult<NurseProfileResponse>> Update(
        Guid userId, [FromBody] UpdateNurseProfileRequest request, CancellationToken ct)
    {
        var updated = await profileService.UpdateProfileAsync(userId, request, ct);
        return Ok(updated);
    }
}
