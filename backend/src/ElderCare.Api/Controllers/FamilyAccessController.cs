using ElderCare.Application.Common.Constants;
using ElderCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElderCare.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Family)]
[Route("api/v1")]
public class FamilyAccessController(IFamilyAccessService access) : ControllerBase
{
    [HttpPost("elderly/{parentId:guid}/family/invitations")]
    public async Task<IActionResult> Invite(Guid parentId, InviteFamilyRequest request, CancellationToken ct)
    {
        await access.InviteAsync(parentId, request, ct);
        return NoContent();
    }

    [HttpGet("family/invitations")]
    public Task<List<FamilyInvitation>> Invitations(CancellationToken ct) => access.InvitationsAsync(ct);

    [HttpPost("family/invitations/{parentId:guid}/accept")]
    public async Task<IActionResult> Accept(Guid parentId, CancellationToken ct)
    {
        await access.RespondAsync(parentId, true, ct);
        return NoContent();
    }

    [HttpDelete("family/invitations/{parentId:guid}")]
    public async Task<IActionResult> Decline(Guid parentId, CancellationToken ct)
    {
        await access.RespondAsync(parentId, false, ct);
        return NoContent();
    }

    [HttpGet("elderly/{parentId:guid}/family")]
    public Task<List<FamilyMemberAccess>> Members(Guid parentId, CancellationToken ct) =>
        access.MembersAsync(parentId, ct);

    [HttpDelete("elderly/{parentId:guid}/family/{userId:guid}")]
    public async Task<IActionResult> Revoke(Guid parentId, Guid userId, CancellationToken ct)
    {
        await access.RevokeAsync(parentId, userId, ct);
        return NoContent();
    }
}
