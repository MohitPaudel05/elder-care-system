using System.ComponentModel.DataAnnotations;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElderCare.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/notifications")]
public class NotificationsController(INotificationInbox inbox) : ControllerBase
{
    [HttpGet]
    public Task<PagedResult<AlertItem>> List([Range(1, 1000000)] int page = 1,
        [Range(1, 100)] int pageSize = 20, CancellationToken ct = default) =>
        inbox.ListAsync(page, pageSize, ct);

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct) =>
        Ok(new { count = await inbox.CountUnreadAsync(ct) });

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        await inbox.MarkReadAsync(id, ct);
        return NoContent();
    }
}
