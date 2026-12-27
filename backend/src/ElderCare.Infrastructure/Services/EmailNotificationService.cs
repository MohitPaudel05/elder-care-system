using ElderCare.Application.Interfaces.External;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ElderCare.Infrastructure.Services;

public class EmailNotificationService(
    AppDbContext db,
    ILogger<EmailNotificationService> logger) : IEmailNotificationService
{
    public async Task SendAttentionAlertAsync(Guid elderlyId, CancellationToken ct = default)
    {
        var recipientCount = await (from link in db.FamilyElderlyLinks
                                    join user in db.Users on link.UserId equals user.Id
                                    where link.ElderlyId == elderlyId && user.IsActive && user.Email != null
                                    select user.Email)
            .Distinct()
            .CountAsync(ct);

        logger.LogInformation("Email delivery is simulated. Eligible recipients: {Count}", recipientCount);
    }
}
