using ElderCare.Application.Common.Constants;
using ElderCare.Application.Common.Models;
using ElderCare.Application.Features.ElderlyProfiles;
using ElderCare.Application.Interfaces.Services;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElderCare.Api.Controllers;

[ApiController]
[Route("api/v1/elderly")]
[Authorize(Roles = $"{Roles.Family},{Roles.Admin}")]
public class ElderlyController(IElderlyService elderly) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Family)]
    public async Task<ActionResult<ElderlyResponse>> Create(CreateElderlyRequest request, CancellationToken ct)
    {
        var created = await elderly.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<ElderlyResponse>>> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await elderly.ListAsync(page, pageSize, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ElderlyResponse>> GetById(Guid id, CancellationToken ct)
        => Ok(await elderly.GetAsync(id, ct));

    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<ElderlyResponse>> Update(
        Guid id, [FromBody] UpdateElderlyRequest request, CancellationToken ct)
        => Ok(await elderly.UpdateAsync(id, request, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await elderly.DeleteAsync(id, ct);
        return NoContent();
    }
}