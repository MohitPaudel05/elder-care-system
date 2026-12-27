using ElderCare.Domain.Entities;
using Shouldly;

namespace ElderCare.Tests.Unit.Features;

public class NotificationRetryTests
{
    [Fact]
    public void RetryDelaysIncreaseThenStop()
    {
        var now = DateTimeOffset.UnixEpoch;
        var notification = new Notification();
        foreach (var minutes in new[] { 1, 2, 4, 8 })
        {
            notification.RecordFailure(now);
            notification.NextAttemptAt.ShouldBe(now.AddMinutes(minutes));
            notification.Status.ShouldBe("Pending");
        }
        notification.RecordFailure(now);
        notification.NextAttemptAt.ShouldBeNull();
        notification.Status.ShouldBe("Failed");
    }
}
