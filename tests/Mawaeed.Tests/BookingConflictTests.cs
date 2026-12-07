using Mawaeed.Web.Data;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Mawaeed.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace Mawaeed.Tests;

/// <summary>
/// الاختبارات دي بتثبت إن منع الحجز المزدوج حاصل في الداتابيز نفسها،
/// مش في الواجهة ولا في كود الخدمة بس.
/// </summary>
public class BookingConflictTests
{
    [Fact]
    public async Task SecondBookingForSameSlot_IsRejected()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var first = await clinic.Bookings.CreateAsync(clinic.Request(date, "10:00", "أحمد محمد", "01012345678"));
        var second = await clinic.Bookings.CreateAsync(clinic.Request(date, "10:00", "منى سعيد", "01198765432"));

        Assert.True(first.Succeeded, first.Error);
        Assert.False(second.Succeeded);
        Assert.Equal(BookingOutcome.SlotTaken, second.Outcome);

        var active = await clinic.Db.Bookings
            .Where(b => b.ServiceId == clinic.Service.Id && b.Status != BookingStatus.Cancelled)
            .ToListAsync();

        Assert.Single(active);
        Assert.Equal("أحمد محمد", active[0].CustomerName);
    }

    [Fact]
    public async Task SameTimeOnAnotherService_IsAllowed()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var other = new Service
        {
            Slug = "nutrition",
            Name = "استشارة تغذية",
            ShortDescription = "برنامج غذائي",
            DurationMinutes = 30,
            Price = 350m,
            IsActive = true,
            SortOrder = 2
        };
        clinic.Db.Services.Add(other);
        await clinic.Db.SaveChangesAsync();

        var first = await clinic.Bookings.CreateAsync(clinic.Request(date, "10:00"));
        var second = await clinic.Bookings.CreateAsync(
            new BookingRequest(other.Id, date, new TimeOnly(10, 0), "سارة فؤاد", "01055555555", null, null));

        Assert.True(first.Succeeded, first.Error);
        Assert.True(second.Succeeded, second.Error);
        Assert.Equal(2, await clinic.Db.Bookings.CountAsync());
    }

    [Fact]
    public async Task CancelledBooking_FreesTheSlotForSomeoneElse()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var first = await clinic.Bookings.CreateAsync(clinic.Request(date, "11:00", "أحمد محمد", "01012345678"));
        Assert.True(first.Succeeded, first.Error);

        var blocked = await clinic.Bookings.CreateAsync(clinic.Request(date, "11:00", "منى سعيد", "01198765432"));
        Assert.Equal(BookingOutcome.SlotTaken, blocked.Outcome);

        first.Booking!.Status = BookingStatus.Cancelled;
        await clinic.Db.SaveChangesAsync();

        var rebooked = await clinic.Bookings.CreateAsync(clinic.Request(date, "11:00", "منى سعيد", "01198765432"));

        Assert.True(rebooked.Succeeded, rebooked.Error);
        Assert.Equal(2, await clinic.Db.Bookings.CountAsync());
        Assert.Equal(1, await clinic.Db.Bookings.CountAsync(b => b.Status != BookingStatus.Cancelled));
    }

    [Fact]
    public async Task DatabaseItself_RejectsDuplicateActiveBooking()
    {
        using var clinic = new ClinicFixture();
        var date = clinic.NextOpenDate();

        var first = await clinic.Bookings.CreateAsync(clinic.Request(date, "12:00"));
        Assert.True(first.Succeeded, first.Error);

        // بنحاول نضرب الفهرس الفريد مباشرة من غير ما نعدي على BookingService خالص.
        var duplicate = new Booking
        {
            ServiceId = clinic.Service.Id,
            CustomerName = "مريض تاني",
            CustomerPhone = "01000000000",
            StartAtUtc = first.Booking!.StartAtUtc,
            EndAtUtc = first.Booking.EndAtUtc,
            Status = BookingStatus.Pending,
            Reference = "MW-TEST1",
            CreatedAtUtc = clinic.Clock.UtcNow
        };

        clinic.Db.Bookings.Add(duplicate);

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => clinic.Db.SaveChangesAsync());
        Assert.Contains("UNIQUE constraint failed", error.InnerException?.Message ?? string.Empty);
        Assert.Contains("Bookings.StartAtUtc", error.InnerException?.Message ?? string.Empty);
        Assert.True(BookingService.IsSlotConflict(error));
    }

    [Fact]
    public async Task PartialUniqueIndex_ExistsInTheDatabaseSchema()
    {
        using var clinic = new ClinicFixture();

        var connection = clinic.Db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT sql FROM sqlite_master WHERE type = 'index' AND name = 'IX_Bookings_Service_Slot_Active';";

        var sql = (string?)await command.ExecuteScalarAsync();

        Assert.NotNull(sql);
        Assert.Contains("UNIQUE", sql);
        Assert.Contains("WHERE", sql);
        Assert.Contains("Status", sql);
    }

    [Fact]
    public async Task ConcurrentRequestsForSameSlot_OnlyOneWins()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mawaeed-concurrency-{Guid.NewGuid():N}.db");
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            DefaultTimeout = 30
        }.ToString();

        var options = new ScheduleOptions
        {
            TimeZoneId = "Africa/Cairo",
            MinLeadMinutes = 30,
            BookingWindowDays = 21,
            VisibleDays = 14
        };

        try
        {
            await using (var setup = new AppDbContext(
                             new DbContextOptionsBuilder<AppDbContext>()
                                 .UseSqlite(connectionString).Options))
            {
                await setup.Database.MigrateAsync();
                setup.Services.Add(new Service
                {
                    Slug = "checkup",
                    Name = "كشف عام",
                    ShortDescription = "فحص",
                    DurationMinutes = 30,
                    Price = 250m,
                    IsActive = true,
                    SortOrder = 1
                });
                foreach (var day in Enum.GetValues<DayOfWeek>())
                {
                    setup.WorkingHours.Add(new WorkingHour
                    {
                        Day = day,
                        IsOpen = day != DayOfWeek.Friday,
                        OpensAt = new TimeSpan(9, 0, 0),
                        ClosesAt = new TimeSpan(17, 0, 0)
                    });
                }

                await setup.SaveChangesAsync();
            }

            var clock = new ClinicClock(Options.Create(options), new FixedTimeProvider(ClinicFixture.DefaultNow));

            var date = clock.Today().AddDays(1);
            while (date.DayOfWeek == DayOfWeek.Friday)
            {
                date = date.AddDays(1);
            }

            var attempts = Enumerable.Range(0, 8).Select(async index =>
            {
                await using var db = new AppDbContext(
                    new DbContextOptionsBuilder<AppDbContext>()
                        .UseSqlite(connectionString).Options);

                var slots = new SlotService(db, clock, Options.Create(options));
                var bookings = new BookingService(db, slots, clock, Options.Create(options));

                return await bookings.CreateAsync(new BookingRequest(
                    1,
                    date,
                    new TimeOnly(10, 0),
                    $"مريض رقم {index}",
                    $"01000000{index:D3}",
                    null,
                    null));
            });

            var results = await Task.WhenAll(attempts);

            Assert.Equal(1, results.Count(r => r.Succeeded));
            Assert.All(results.Where(r => !r.Succeeded),
                r => Assert.Equal(BookingOutcome.SlotTaken, r.Outcome));

            await using var verify = new AppDbContext(
                new DbContextOptionsBuilder<AppDbContext>()
                    .UseSqlite(connectionString).Options);

            Assert.Equal(1, await verify.Bookings.CountAsync());
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
