namespace ElderCare.Application.Features.NurseAssignments;

internal static class WeeklySchedule
{
    private static readonly HashSet<string> Weekdays = Enum.GetNames<DayOfWeek>()
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public const string Message = "Choose one or two distinct weekdays matching the weekly visit frequency.";

    public static bool IsValid(int? frequency, List<string>? days) =>
        days is { Count: 1 or 2 } &&
        (frequency == null || days.Count == frequency) &&
        days.All(day => !string.IsNullOrWhiteSpace(day) && Weekdays.Contains(day.Trim())) &&
        days.Select(day => day.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() == days.Count;
}
