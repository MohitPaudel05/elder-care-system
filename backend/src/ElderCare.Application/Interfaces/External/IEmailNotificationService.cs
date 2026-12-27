namespace ElderCare.Application.Interfaces.External;

public interface IEmailNotificationService
{
    Task SendAsync(string recipient, Guid notificationId, CancellationToken ct);
}
