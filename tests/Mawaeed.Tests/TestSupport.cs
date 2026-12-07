using Mawaeed.Web.Data;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Mawaeed.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mawaeed.Tests;

/// <summary>وقت ثابت عشان الاختبارات تبقى حتمية مش متأثرة بالساعة الحقيقية.</summary>
public sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;

    public FixedTimeProvider(DateTimeOffset now) => _now = now;

    public override DateTimeOffset GetUtcNow() => _now;
}

/// <summary>
/// بيجهز داتابيز SQLite حقيقية في الذاكرة بنفس الميجريشن بتاع الإنتاج،
/// عشان الاختبارات تجرب نفس القيود اللي هتشتغل على السيرفر.
/// </summary>
public sealed class ClinicFixture : IDisposable
{
    /// <summary>الاثنين 7 ديسمبر 2026، 8 الصبح بتوقيت القاهرة.</summary>
    public static readonly DateTimeOffset DefaultNow = new(2026, 12, 7, 6, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection;

    public ClinicFixture(DateTimeOffset? now = null)
    {
        Config = new ScheduleOptions
        {
            TimeZoneId = "Africa/Cairo",
            GapMinutes = 0,
            MinLeadMinutes = 30,
            BookingWindowDays = 21,
            VisibleDays = 14
        };

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options);

        Db.Database.Migrate();

        Clock = new ClinicClock(Microsoft.Extensions.Options.Options.Create(Config), new FixedTimeProvider(now ?? DefaultNow));
        Slots = new SlotService(Db, Clock, Microsoft.Extensions.Options.Options.Create(Config));
        Bookings = new BookingService(Db, Slots, Clock, Microsoft.Extensions.Options.Options.Create(Config));

        Seed();
    }

    public ScheduleOptions Config { get; }
    public AppDbContext Db { get; }
    public ClinicClock Clock { get; }
    public SlotService Slots { get; }
    public BookingService Bookings { get; }
    public Service Service { get; private set; } = null!;

    private void Seed()
    {
        Service = new Service
        {
            Slug = "checkup",
            Name = "كشف عام",
            ShortDescription = "فحص شامل",
            DurationMinutes = 30,
            Price = 250m,
            Icon = "stethoscope",
            IsActive = true,
            SortOrder = 1
        };

        Db.Services.Add(Service);

        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            Db.WorkingHours.Add(new WorkingHour
            {
                Day = day,
                IsOpen = day != DayOfWeek.Friday,
                OpensAt = new TimeSpan(9, 0, 0),
                ClosesAt = new TimeSpan(17, 0, 0)
            });
        }

        Db.SaveChanges();
    }

    /// <summary>أقرب يوم مفتوح بعد عدد أيام معين (الجمعة مقفول).</summary>
    public DateOnly NextOpenDate(int minDaysAhead = 1)
    {
        var date = Clock.Today().AddDays(minDaysAhead);
        while (date.DayOfWeek == DayOfWeek.Friday)
        {
            date = date.AddDays(1);
        }

        return date;
    }

    public BookingRequest Request(DateOnly date, string slot = "10:00", string name = "أحمد محمد علي",
        string phone = "01012345678") =>
        new(Service.Id, date, TimeOnly.Parse(slot), name, phone, null, null);

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
