using ElderCare.Application.Features.Visits;
using ElderCare.Application.Interfaces.External;
using ElderCare.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ElderCare.Infrastructure.Services;

public class EmailNotificationService(
    AppDbContext db,
    ILogger<EmailNotificationService> logger) : IEmailNotificationService
{
    public async Task SendAttentionAlertAsync(
        Guid elderlyId,
        string elderlyName,
        string attentionDetails,
        HealthVitalsResponse? vitals,
        CancellationToken ct = default)
    {
        // Query email addresses of all family members linked to this parent
        var familyEmails = await (from link in db.FamilyElderlyLinks
                                  join user in db.Users on link.UserId equals user.Id
                                  where link.ElderlyId == elderlyId && user.IsActive && user.Email != null
                                  select user.Email)
                                  .Distinct()
                                  .ToListAsync(ct);

        var vitalsSummary = vitals != null
            ? $"Vitals Recorded: BP {vitals.SystolicBp}/{vitals.DiastolicBp} mmHg, Blood Sugar {vitals.BloodSugar} mg/dL ({vitals.BloodSugarContext}), Heart Rate {vitals.HeartRate} BPM, Temp {vitals.TemperatureCelsius}°C, SpO2 {vitals.SpO2}%, Weight {vitals.WeightKg} kg"
            : "No vitals recorded.";

        foreach (var email in familyEmails)
        {
            // In a production setup, this sends via SMTP/SendGrid/SES.
            // Currently structured with clean logging for simulated delivery in development/staging.
            logger.LogWarning(
                "[NOTIFICATION ALERT] To: {Email} | Subject: Health Attention Flag for {ElderlyName} | Details: {AttentionDetails} | {VitalsSummary}",
                email, elderlyName, attentionDetails, vitalsSummary);
        }
    }
}
