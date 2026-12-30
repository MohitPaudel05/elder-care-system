using ElderCare.Application.Common.Constants;
using ElderCare.Application.Features.NurseAssignments;
using ElderCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElderCare.Api.Controllers;

[ApiController]
[Authorize]
public class NurseAssignmentsController(INurseAssignmentService assignmentService) : ControllerBase
{
    [HttpPost("api/v1/admin/nurse-assignments")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<NurseAssignmentResponse>> Create(
        [FromBody] CreateNurseAssignmentRequest request, CancellationToken ct)
    {
        var created = await assignmentService.AssignNurseAsync(request, ct);
        return CreatedAtAction(nameof(GetActiveForElderly), new { elderlyId = created.ElderlyId }, created);
    }

    [HttpGet("api/v1/admin/nurse-assignments")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<List<NurseAssignmentResponse>>> ListAll(
        [FromQuery] bool? onlyActive, CancellationToken ct)
    {
        var list = await assignmentService.ListAllAsync(onlyActive, ct);
        return Ok(list);
    }

    [HttpPatch("api/v1/admin/nurse-assignments/{id:guid}")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<NurseAssignmentResponse>> Update(
        Guid id, [FromBody] UpdateNurseAssignmentRequest request, CancellationToken ct)
    {
        var updated = await assignmentService.UpdateAssignmentAsync(id, request, ct);
        return Ok(updated);
    }

    [HttpPost("api/v1/admin/nurse-assignments/{id:guid}/end")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> End(Guid id, CancellationToken ct)
    {
        await assignmentService.EndAssignmentAsync(id, ct);
        return NoContent();
    }

    [HttpGet("api/v1/elderly/{elderlyId:guid}/assigned-nurse")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<NurseAssignmentResponse>> GetActiveForElderly(
        Guid elderlyId, CancellationToken ct)
    {
        var assignment = await assignmentService.GetActiveForElderlyAsync(elderlyId, ct);
        return Ok(assignment);
    }

    [HttpGet("api/v1/elderly/{elderlyId:guid}/nurse-assignments")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family}")]
    public async Task<ActionResult<List<NurseAssignmentResponse>>> ListForElderly(
        Guid elderlyId, CancellationToken ct)
    {
        var history = await assignmentService.ListForElderlyAsync(elderlyId, ct);
        return Ok(history);
    }

    [HttpGet("api/v1/nurse/parents/{elderlyId:guid}")]
    [Authorize(Roles = Roles.Nurse)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<NurseParentResponse>> HomeVisit(Guid elderlyId, CancellationToken ct)
        => Ok(await assignmentService.GetHomeVisitAsync(elderlyId, ct));

    [HttpGet("api/v1/nurse/my-assignments")]
    [Authorize(Roles = Roles.Nurse)]
    public async Task<ActionResult<List<NurseAssignmentResponse>>> ListMyAssignments(CancellationToken ct)
    {
        var assignments = await assignmentService.ListMyAssignmentsAsync(ct);
        return Ok(assignments);
    }
}
