using Mawaeed.Web.Models;
using Xunit;

namespace Mawaeed.Tests;

/// <summary>اختبارات التحقق اللي بيحصل على السيرفر قبل أي حفظ.</summary>
public class BookingValidationTests
{
    [Fact]
    public async Task ValidBooking_IsSavedAsPendingWithAReference()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var result = await clinic.Bookings.CreateAsync(clinic.Request(date, "13:00"));

        Assert.True(result.Succeeded, result.Error);
        var booking = result.Booking!;
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.StartsWith("MW-", booking.Reference);
        Assert.Equal(5, booking.Reference.Length - 3);
        Assert.Equal(30, (booking.EndAtUtc - booking.StartAtUtc).TotalMinutes);
        Assert.Equal("01012345678", booking.CustomerPhone);
    }

    [Fact]
    public async Task PhoneWithCountryCode_IsNormalizedToLocalFormat()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var result = await clinic.Bookings.CreateAsync(
            clinic.Request(date, "13:00", phone: "+20 100 123 4567"));

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal("01001234567", result.Booking!.CustomerPhone);
    }

    [Fact]
    public async Task InvalidPhone_IsRejected()
    {
        using var clinic = new ClinicFixture();

        var result = await clinic.Bookings.CreateAsync(
            clinic.Request(clinic.NextOpenDate(), "13:00", phone: "01012abc"));

        Assert.Equal(BookingOutcome.ValidationFailed, result.Outcome);
        Assert.Contains("الموبايل", result.Error);
    }

    [Fact]
    public async Task TooShortName_IsRejected()
    {
        using var clinic = new ClinicFixture();

        var result = await clinic.Bookings.CreateAsync(
            clinic.Request(clinic.NextOpenDate(), "13:00", name: "أح"));

        Assert.Equal(BookingOutcome.ValidationFailed, result.Outcome);
        Assert.Contains("الاسم", result.Error);
    }

    [Fact]
    public async Task DateInThePast_IsRejected()
    {
        using var clinic = new ClinicFixture();
        var past = clinic.Clock.Today().AddDays(-1);

        var result = await clinic.Bookings.CreateAsync(clinic.Request(past, "10:00"));

        Assert.False(result.Succeeded);
        Assert.Equal(BookingOutcome.SlotInvalid, result.Outcome);
    }

    [Fact]
    public async Task InactiveService_IsRejected()
    {
        using var clinic = new ClinicFixture();
        clinic.Service.IsActive = false;
        await clinic.Db.SaveChangesAsync();

        var result = await clinic.Bookings.CreateAsync(clinic.Request(clinic.NextOpenDate(), "10:00"));

        Assert.Equal(BookingOutcome.ServiceNotFound, result.Outcome);
    }

    [Fact]
    public async Task SlotInsideAClosedDay_IsRejected()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();
        clinic.Db.ClosedDays.Add(new ClosedDay { Date = date, Reason = "إجازة" });
        await clinic.Db.SaveChangesAsync();

        var result = await clinic.Bookings.CreateAsync(clinic.Request(date, "10:00"));

        Assert.Equal(BookingOutcome.SlotInvalid, result.Outcome);
        Assert.Contains("إجازة", result.Error);
    }
}
