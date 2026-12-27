namespace ElderCare.Application.Services;

public static class MissedVisitPolicy
{
    // At the cutoff the current day becomes due. Include older days after downtime.
    public static DateOnly LastDueDay(DateTimeOffset localNow, TimeOnly cutoff)
    {
        var day = DateOnly.FromDateTime(localNow.DateTime);
        return TimeOnly.FromDateTime(localNow.DateTime) >= cutoff ? day : day.AddDays(-1);
    }
}
