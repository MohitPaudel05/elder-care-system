using ElderCare.Application.Interfaces.External;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace ElderCare.Infrastructure.Services;

public class EmailNotificationService(IConfiguration configuration) : IEmailNotificationService
{
    public async Task SendAsync(string recipient, Guid notificationId, CancellationToken ct)
    {
        var config = configuration.GetSection("Smtp");
        var port = int.Parse(config["Port"] ?? "587");
        var message = new MimeMessage();
        var from = MailboxAddress.Parse(config["From"]!);
        message.From.Add(from);
        message.To.Add(MailboxAddress.Parse(recipient));
        message.MessageId = $"{notificationId:N}@{from.Address.Split('@').Last()}";
        message.Subject = "WeCare account update";
        message.Body = new TextPart("plain") { Text = "You have a new update. Sign in to WeCare to review it." };

        using var client = new SmtpClient { Timeout = 15000 };
        await client.ConnectAsync(config["Host"], port,
            port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, ct);
        if (!string.IsNullOrEmpty(config["Username"]))
            await client.AuthenticateAsync(config["Username"], config["Password"], ct);
        await client.SendAsync(message, ct);
    }
}
