using ElderCare.Application.Common.Constants;
using ElderCare.Application.Features.EmergencyContacts;
using ElderCare.Application.Interfaces.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElderCare.Api.Controllers;

[ApiController]
[Route("api/v1/elderly/{elderlyId:guid}/emergency-contacts")]
[Authorize(Roles = $"{Roles.Family},{Roles.Admin}")]
public class EmergencyContactsController(IEmergencyContactService service) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = Roles.Family)]
    public async Task<ActionResult<EmergencyContactResponse>> Create(
        Guid elderlyId, [FromBody] CreateEmergencyContactRequest request, CancellationToken ct)
    {
        var created = await service.CreateAsync(elderlyId, request, ct);
        return CreatedAtAction(nameof(GetById), new { elderlyId, contactId = created.Id }, created);
    }

    [HttpGet]
    public async Task<ActionResult<List<EmergencyContactResponse>>> List(
        Guid elderlyId, CancellationToken ct)
    {
        var contacts = await service.ListAsync(elderlyId, ct);
        return Ok(contacts);
    }

    [HttpGet("{contactId:guid}")]
    public async Task<ActionResult<EmergencyContactResponse>> GetById(
        Guid elderlyId, Guid contactId, CancellationToken ct)
    {
        var contact = await service.GetByIdAsync(elderlyId, contactId, ct);
        return Ok(contact);
    }

    [HttpPatch("{contactId:guid}")]
    [Authorize(Roles = Roles.Family)]
    public async Task<ActionResult<EmergencyContactResponse>> Update(
        Guid elderlyId, Guid contactId, [FromBody] UpdateEmergencyContactRequest request, CancellationToken ct)
    {
        var updated = await service.UpdateAsync(elderlyId, contactId, request, ct);
        return Ok(updated);
    }

    [HttpDelete("{contactId:guid}")]
    [Authorize(Roles = Roles.Family)]
    public async Task<IActionResult> Delete(
        Guid elderlyId, Guid contactId, CancellationToken ct)
    {
        await service.DeleteAsync(elderlyId, contactId, ct);
        return NoContent();
    }
}
