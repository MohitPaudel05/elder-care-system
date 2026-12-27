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
        var host = config["Host"] ?? throw new InvalidOperationException("Missing SMTP host.");
        var username = config["Username"];
        var port = int.Parse(config["Port"] ?? "587");
        var message = new MimeMessage();
        var from = MailboxAddress.Parse(config["From"] ?? throw new InvalidOperationException("Missing SMTP sender."));
        message.From.Add(from);
        message.To.Add(MailboxAddress.Parse(recipient));
        message.MessageId = $"{notificationId:N}@{from.Address.Split('@').Last()}";
        message.Subject = "WeCare account update";
        message.Body = new TextPart("plain") { Text = "You have a new update. Sign in to WeCare to review it." };

        using var client = new SmtpClient { Timeout = 15000 };
        await client.ConnectAsync(host, port,
            port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, ct);
        if (!string.IsNullOrEmpty(username))
            await client.AuthenticateAsync(username,
                config["Password"] ?? throw new InvalidOperationException("Missing SMTP credentials."), ct);
        await client.SendAsync(message, ct);
    }
}
