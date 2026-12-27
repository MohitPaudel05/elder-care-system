using ElderCare.Application.Services;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class MissedVisitPolicyTests
{
    [Theory]
    [InlineData(19, 59, 31)]
    [InlineData(20, 0, 1)]
    [InlineData(23, 59, 1)]
    public void CutoffUsesLocalDay(int hour, int minute, int expected)
    {
        var time = new DateTimeOffset(2027, 1, 1, hour, minute, 0, TimeSpan.FromMinutes(345));
        MissedVisitPolicy.LastDueDay(time, new TimeOnly(20, 0)).Day.ShouldBe(expected);
    }
}
