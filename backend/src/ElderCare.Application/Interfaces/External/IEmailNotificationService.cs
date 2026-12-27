namespace ElderCare.Application.Interfaces.External;

public interface IEmailNotificationService
{
    Task SendAttentionAlertAsync(Guid elderlyId, CancellationToken ct = default);
}
