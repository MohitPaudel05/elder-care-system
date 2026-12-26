using ElderCare.Application.Features.Visits;

namespace ElderCare.Application.Interfaces.External;

public interface IEmailNotificationService
{
    Task SendAttentionAlertAsync(
        Guid elderlyId,
        string elderlyName,
        string attentionDetails,
        HealthVitalsResponse? vitals,
        CancellationToken ct = default);
}
