using ElderCare.Application.Features.Auth;
using ElderCare.Application.Interfaces.External;
using ElderCare.Infrastructure.Identity;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;

namespace ElderCare.Infrastructure.Services;

public class EmailNotificationService(IConfiguration configuration)
    : IEmailNotificationService, IPasswordResetEmail, IVerificationEmail
{
    public Task SendAsync(string recipient, Guid notificationId, CancellationToken ct) =>
        SendMessageAsync(recipient, notificationId, "WeCare account update",
            "You have a new update. Sign in to WeCare to review it.", ct);

    public Task SendResetAsync(string recipient, string token, CancellationToken ct) =>
        SendMessageAsync(recipient, Guid.NewGuid(), "Reset your WeCare password",
            $"Use this token to reset your WeCare password within {AccountEmailQueue.LifetimeMinutes} minutes.\n\n" +
            $"{token}\n\nDo not share this token. If you did not request a reset, ignore this email.", ct);

    public Task SendVerificationAsync(string recipient, string token, CancellationToken ct) =>
        SendMessageAsync(recipient, Guid.NewGuid(), "Verify your WeCare email address",
            $"Sign in to WeCare and enter this token within {AccountEmailQueue.LifetimeMinutes} minutes to verify your email address.\n\n" +
            $"{token}\n\nDo not share this token. If you did not request verification, ignore this email.", ct);

    private async Task SendMessageAsync(string recipient, Guid id, string subject, string body, CancellationToken ct)
    {
        var config = configuration.GetSection("Smtp");
        var host = config["Host"] ?? throw new InvalidOperationException("Missing SMTP host.");
        var username = config["Username"];
        var port = int.Parse(config["Port"] ?? "587");
        var message = new MimeMessage();
        var from = MailboxAddress.Parse(config["From"] ?? throw new InvalidOperationException("Missing SMTP sender."));
        message.From.Add(from);
        message.To.Add(MailboxAddress.Parse(recipient));
        message.MessageId = $"{id:N}@{from.Address.Split('@').Last()}";
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient { Timeout = 15000 };
        await client.ConnectAsync(host, port,
            port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls, ct);
        if (!string.IsNullOrEmpty(username))
            await client.AuthenticateAsync(username,
                config["Password"] ?? throw new InvalidOperationException("Missing SMTP credentials."), ct);
        await client.SendAsync(message, ct);
    }
}
