using Mawaeed.Web.Models;
using Xunit;

namespace Mawaeed.Tests;

/// <summary>اختبارات توليد المواعيد: المواعيد بتتولد من مواعيد العمل ومدة الخدمة.</summary>
public class SlotServiceTests
{
    [Fact]
    public async Task SlotsStartOnTheHour_AndStepByServiceDuration()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var day = await clinic.Slots.GetDayAsync(clinic.Service, date);

        Assert.False(day.IsClosed);
        Assert.Equal("09:00", day.Slots[0].StartLocal);
        Assert.Equal("09:30", day.Slots[1].StartLocal);
        Assert.Equal("16:30", day.Slots[^1].StartLocal);
        Assert.Equal(16, day.Slots.Count);
    }

    [Fact]
    public async Task Friday_IsClosed()
    {
        using var clinic = new ClinicFixture();

        var friday = clinic.Clock.Today().AddDays(1);
        while (friday.DayOfWeek != DayOfWeek.Friday)
        {
            friday = friday.AddDays(1);
        }

        var day = await clinic.Slots.GetDayAsync(clinic.Service, friday);

        Assert.True(day.IsClosed);
        Assert.Empty(day.Slots);
        Assert.Equal(0, day.AvailableCount);
    }

    [Fact]
    public async Task ExplicitClosedDay_HasNoSlots()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();
        clinic.Db.ClosedDays.Add(new ClosedDay { Date = date, Reason = "إجازة العيادة" });
        await clinic.Db.SaveChangesAsync();

        var day = await clinic.Slots.GetDayAsync(clinic.Service, date);

        Assert.True(day.IsClosed);
        Assert.Equal("إجازة العيادة", day.ClosedReason);
    }

    [Fact]
    public async Task BookedSlot_ShowsAsUnavailable()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var created = await clinic.Bookings.CreateAsync(clinic.Request(date, "10:00"));
        Assert.True(created.Succeeded, created.Error);

        var day = await clinic.Slots.GetDayAsync(clinic.Service, date);
        var slot = day.Slots.Single(s => s.StartLocal == "10:00");

        Assert.False(slot.Available);
        Assert.Equal(15, day.AvailableCount);
    }

    [Fact]
    public async Task PastSlots_AreNotBookable()
    {
        // الساعة 12 الضهر بتوقيت القاهرة، وأقل مدة حجز نص ساعة.
        using var clinic = new ClinicFixture(new DateTimeOffset(2026, 12, 7, 10, 0, 0, TimeSpan.Zero));
        var today = clinic.Clock.Today();

        var day = await clinic.Slots.GetDayAsync(clinic.Service, today);

        Assert.All(day.Slots.Where(s => s.StartLocal is "09:00" or "10:00" or "11:00" or "12:00"),
            s => Assert.False(s.Available));
        Assert.True(day.Slots.Single(s => s.StartLocal == "12:30").Available);
    }

    [Fact]
    public async Task TimeOutsideTheGrid_IsRejected()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var result = await clinic.Slots.CheckSlotAsync(clinic.Service, date, new TimeOnly(10, 10));

        Assert.False(result.Ok);
        Assert.Contains("مواعيد الخدمة", result.Error);
    }

    [Fact]
    public async Task BookingBeyondTheWindow_IsRejected()
    {
        using var clinic = new ClinicFixture();
        var far = clinic.Clock.Today().AddDays(clinic.Config.BookingWindowDays + 1);

        var result = await clinic.Slots.CheckSlotAsync(clinic.Service, far, new TimeOnly(10, 0));

        Assert.False(result.Ok);
        Assert.Contains("يوم", result.Error);
    }
}
