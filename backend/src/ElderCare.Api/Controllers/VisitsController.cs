using System.ComponentModel.DataAnnotations;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Features.Visits;
using ElderCare.Application.Interfaces.Services;
using ElderCare.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElderCare.Api.Controllers;

[ApiController]
[Authorize]
public class VisitsController(
    IVisitService visitService,
    IVisitSchedulerService schedulerService) : ControllerBase
{
    [HttpGet("api/v1/visits/{id:guid}")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<VisitResponse>> GetById(Guid id, CancellationToken ct)
    {
        var visit = await visitService.GetByIdAsync(id, ct);
        return Ok(visit);
    }

    [HttpPost("api/v1/visits/{id:guid}/complete")]
    [Authorize(Roles = Roles.Nurse)]
    public async Task<ActionResult<VisitResponse>> Complete(
        Guid id, [FromBody] CompleteVisitRequest request, CancellationToken ct)
    {
        var completed = await visitService.CompleteVisitAsync(id, request, ct);
        return Ok(completed);
    }

    [HttpPost("api/v1/visits/adhoc")]
    [Authorize(Roles = Roles.Nurse)]
    public async Task<ActionResult<VisitResponse>> CreateAdHoc(
        [FromBody] CreateAdHocVisitRequest request, CancellationToken ct)
    {
        var created = await visitService.CreateAdHocVisitAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPost("api/v1/visits/{id:guid}/cancel")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Nurse}")]
    public async Task<IActionResult> Cancel(
        Guid id, [FromBody] CancelVisitRequest request, CancellationToken ct)
    {
        await visitService.CancelVisitAsync(id, request, ct);
        return NoContent();
    }

    [HttpGet("api/v1/nurse/visits")]
    [Authorize(Roles = Roles.Nurse)]
    public async Task<ActionResult<List<VisitResponse>>> ListNurseVisits(
        [FromQuery] string? status,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [Range(1, 1000000)] int page = 1, [Range(1, 100)] int? pageSize = null,
        CancellationToken ct = default)
    {
        if (page > 1 && pageSize == null) return BadRequest("Specify pageSize when paging.");
        VisitStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<VisitStatus>(status, true, out var parsed) || !Enum.IsDefined(parsed))
                return BadRequest("Invalid visit status.");
            parsedStatus = parsed;
        }

        var visits = await visitService.ListNurseVisitsAsync(parsedStatus, fromDate, toDate, page, pageSize, ct);
        return Ok(visits);
    }

    [HttpGet("api/v1/elderly/{elderlyId:guid}/visits")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<List<VisitResponse>>> ListElderlyVisits(
        Guid elderlyId,
        [FromQuery] string? status,
        [Range(1, 1000000)] int page = 1, [Range(1, 100)] int? pageSize = null,
        CancellationToken ct = default)
    {
        if (page > 1 && pageSize == null) return BadRequest("Specify pageSize when paging.");
        VisitStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<VisitStatus>(status, true, out var parsed) || !Enum.IsDefined(parsed))
                return BadRequest("Invalid visit status.");
            parsedStatus = parsed;
        }

        var visits = await visitService.ListElderlyVisitsAsync(elderlyId, parsedStatus, page, pageSize, ct);
        return Ok(visits);
    }

    [HttpGet("api/v1/elderly/{elderlyId:guid}/visits/latest")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<VisitResponse>> GetLatestCompleted(
        Guid elderlyId, CancellationToken ct)
    {
        var visit = await visitService.GetLatestCompletedVisitAsync(elderlyId, ct);
        if (visit == null)
            return NotFound("No completed visits found for this parent.");

        return Ok(visit);
    }

    [HttpGet("api/v1/elderly/{elderlyId:guid}/vitals/latest")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<VitalsHistoryPointResponse>> LatestVitals(Guid elderlyId, CancellationToken ct)
    {
        var records = await visitService.GetVitalsHistoryAsync(elderlyId, 1, ct);
        return records.Count == 0 ? NotFound() : Ok(records[0]);
    }

    [HttpGet("api/v1/elderly/{elderlyId:guid}/vitals/history")]
    [Authorize(Roles = $"{Roles.Admin},{Roles.Family},{Roles.Nurse}")]
    public async Task<ActionResult<List<VitalsHistoryPointResponse>>> GetVitalsHistory(
        Guid elderlyId,
        [FromQuery] int count = 30,
        CancellationToken ct = default)
    {
        var history = await visitService.GetVitalsHistoryAsync(elderlyId, count, ct);
        return Ok(history);
    }

    [HttpPost("api/v1/admin/visits/generate-recurring")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<ActionResult<object>> GenerateRecurring(
        [FromQuery] int weeksAhead = 2, CancellationToken ct = default)
    {
        weeksAhead = Math.Clamp(weeksAhead, 1, 8);
        var count = await schedulerService.GenerateRecurringVisitsAsync(weeksAhead, ct);
        return Ok(new { generatedVisits = count, weeksAhead });
    }
}
