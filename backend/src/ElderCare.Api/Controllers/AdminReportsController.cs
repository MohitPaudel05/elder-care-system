using System.ComponentModel.DataAnnotations;
using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ElderCare.Api.Controllers;

[ApiController]
[Authorize(Roles = Roles.Admin)]
[Route("api/v1/admin/reports")]
public class AdminReportsController(IAdminReports reports) : ControllerBase
{
    [HttpGet("visits")]
    public Task<VisitCounts> Visits([BindRequired] DateOnly from, [BindRequired] DateOnly to,
        Guid? nurseId, CancellationToken ct) => reports.Visits(from, to, nurseId, ct);

    [HttpGet("assignments")]
    public Task<AssignmentCounts> Assignments([BindRequired] DateOnly from, [BindRequired] DateOnly to,
        Guid? nurseId, CancellationToken ct) => reports.Assignments(from, to, nurseId, ct);

    [HttpGet("missed")]
    public Task<PagedResult<MissedRecord>> Missed([BindRequired] DateOnly from, [BindRequired] DateOnly to,
        Guid? nurseId, [Range(1, 1000000)] int page = 1, [Range(1, 100)] int pageSize = 20, CancellationToken ct = default)
        => reports.Missed(from, to, nurseId, page, pageSize, ct);

    [HttpGet("notifications")]
    public Task<PagedResult<DeliveryRecord>> Log([BindRequired] DateOnly from, [BindRequired] DateOnly to,
        [AllowedValues("Email", "InApp", null)] string? channel, [AllowedValues("Pending", "Sent", "Failed", "Suppressed", "Delivered", null)] string? status,
        [Range(1, 1000000)] int page = 1, [Range(1, 100)] int pageSize = 20, CancellationToken ct = default)
        => reports.Log(from, to, channel, status, page, pageSize, ct);
}
