using Mawaeed.Web.Data;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Mawaeed.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mawaeed.Web.Services;

public enum SlotProblem
{
    None = 0,
    Closed,
    NotOnGrid,
    InThePast,
    OutsideWindow,
    Taken
}

public record SlotCheck(
    bool Ok,
    SlotProblem Problem,
    string? Error,
    DateTime StartUtc,
    DateTime EndUtc,
    TimeOnly StartLocal,
    TimeOnly EndLocal)
{
    public static SlotCheck Invalid(SlotProblem problem, string error) =>
        new(false, problem, error, default, default, default, default);
}

/// <summary>
/// بيولّد المواعيد المتاحة من مواعيد عمل العيادة + مدة الخدمة، وبيشيل منه
/// المواعيد المحجوزة. الاختيار ده هو نفس اللي بيتحقق منه السيرفر وقت الحفظ،
/// فمفيش فرق بين اللي الواجهة بتعرضه واللي السيرفر بيقبله.
/// </summary>
public class SlotService
{
    private readonly AppDbContext _db;
    private readonly ClinicClock _clock;
    private readonly ScheduleOptions _options;

    public SlotService(AppDbContext db, ClinicClock clock, IOptions<ScheduleOptions> options)
    {
        _db = db;
        _clock = clock;
        _options = options.Value;
    }

    public Task<List<Service>> GetActiveServicesAsync(CancellationToken ct = default) =>
        _db.Services.AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.SortOrder)
            .ToListAsync(ct);

    public Task<Service?> GetActiveServiceAsync(int id, CancellationToken ct = default) =>
        _db.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id && s.IsActive, ct);

    public async Task<DayAvailability> GetDayAsync(Service service, DateOnly date, CancellationToken ct = default)
    {
        var closed = await GetClosedReasonAsync(date, ct);
        if (closed is not null)
        {
            return DayAvailability.Closed(date, closed);
        }

        var workingHour = await _db.WorkingHours.AsNoTracking()
            .FirstOrDefaultAsync(w => w.Day == date.DayOfWeek, ct);

        if (workingHour is null || !workingHour.IsOpen)
        {
            return DayAvailability.Closed(date, "العيادة مغلقة في اليوم ده");
        }

        var starts = BuildStartTimes(service, workingHour, date);
        if (starts.Count == 0)
        {
            return DayAvailability.Closed(date, "مفيش مواعيد متاحة للخدمة دي في اليوم ده");
        }

        var (fromUtc, toUtc) = _clock.DayRangeUtc(date);

        var takenStarts = await _db.Bookings.AsNoTracking()
            .Where(b => b.ServiceId == service.Id
                        && b.Status != BookingStatus.Cancelled
                        && b.StartAtUtc >= fromUtc
                        && b.StartAtUtc < toUtc)
            .Select(b => b.StartAtUtc)
            .ToListAsync(ct);

        var taken = takenStarts.Select(Normalize).ToHashSet();
        var earliest = _clock.UtcNow.AddMinutes(_options.MinLeadMinutes);

        var slots = new List<SlotView>(starts.Count);
        foreach (var startLocal in starts)
        {
            var startUtc = _clock.ToUtc(startLocal);
            var endLocal = startLocal.AddMinutes(service.DurationMinutes);
            var isPast = startUtc < earliest;
            var isTaken = taken.Contains(Normalize(startUtc));

            slots.Add(new SlotView(
                startUtc,
                startLocal.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture),
                Formats.Time(startLocal),
                Formats.Time(endLocal),
                Available: !isPast && !isTaken,
                IsPast: isPast));
        }

        return new DayAvailability { Date = date, Slots = slots };
    }

    public async Task<IReadOnlyList<DaySummary>> GetUpcomingDaysAsync(
        Service service,
        DateOnly from,
        int days,
        CancellationToken ct = default)
    {
        var summaries = new List<DaySummary>(days);
        var today = _clock.Today();

        for (var i = 0; i < days; i++)
        {
            var date = from.AddDays(i);
            var day = await GetDayAsync(service, date, ct);

            summaries.Add(new DaySummary(
                date,
                Formats.Weekday(date),
                date.Day.ToString(Formats.Arabic),
                Formats.Month(date),
                day.AvailableCount,
                day.IsClosed,
                day.ClosedReason,
                date == today));
        }

        return summaries;
    }

    /// <summary>
    /// بيتأكد إن الموعد المطلوب فعلاً ضمن شبكة مواعيد الخدمة في اليوم ده،
    /// مش في الماضي، ومش محجوز. ده التحقق اللي بيحصل على السيرفر.
    /// </summary>
    public async Task<SlotCheck> CheckSlotAsync(
        Service service,
        DateOnly date,
        TimeOnly startLocal,
        CancellationToken ct = default)
    {
        var closed = await GetClosedReasonAsync(date, ct);
        if (closed is not null)
        {
            return SlotCheck.Invalid(SlotProblem.Closed, closed);
        }

        var workingHour = await _db.WorkingHours.AsNoTracking()
            .FirstOrDefaultAsync(w => w.Day == date.DayOfWeek, ct);

        if (workingHour is null || !workingHour.IsOpen)
        {
            return SlotCheck.Invalid(SlotProblem.Closed, "العيادة مغلقة في اليوم ده");
        }

        var starts = BuildStartTimes(service, workingHour, date);
        if (!starts.Contains(date.ToDateTime(startLocal)))
        {
            return SlotCheck.Invalid(SlotProblem.NotOnGrid, "الوقت المختار مش من ضمن مواعيد الخدمة دي، اختار موعد تاني من المعروض");
        }

        var startUtc = _clock.ToUtc(date.ToDateTime(startLocal));
        var endUtc = startUtc.AddMinutes(service.DurationMinutes);

        if (startUtc < _clock.UtcNow.AddMinutes(_options.MinLeadMinutes))
        {
            return SlotCheck.Invalid(SlotProblem.InThePast, "الموعد ده عدّى أو قريب جدًا، اختار وقت بعد كده");
        }

        var today = _clock.Today();
        if (date < today)
        {
            return SlotCheck.Invalid(SlotProblem.InThePast, "مش ممكن تحجز في تاريخ قديم");
        }

        if (date > today.AddDays(_options.BookingWindowDays))
        {
            return SlotCheck.Invalid(SlotProblem.OutsideWindow, $"الحجز متاح لحد {_options.BookingWindowDays} يوم قدّام بس");
        }

        var isTaken = await _db.Bookings.AsNoTracking()
            .AnyAsync(b => b.ServiceId == service.Id
                           && b.StartAtUtc == startUtc
                           && b.Status != BookingStatus.Cancelled, ct);

        if (isTaken)
        {
            return SlotCheck.Invalid(SlotProblem.Taken, "الموعد ده اتحجز من حد تاني، اختار موعد مختلف");
        }

        return new SlotCheck(
            true,
            SlotProblem.None,
            null,
            startUtc,
            endUtc,
            startLocal,
            startLocal.AddMinutes(service.DurationMinutes));
    }

    public async Task<string?> GetClosedReasonAsync(DateOnly date, CancellationToken ct = default)
    {
        var closed = await _db.ClosedDays.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Date == date, ct);

        return closed?.Reason;
    }

    /// <summary>شبكة بدايات المواعيد ليوم واحد (وقت محلي)، كل مدة خدمة + الفاصل.</summary>
    public List<DateTime> BuildStartTimes(Service service, WorkingHour workingHour, DateOnly date)
    {
        var result = new List<DateTime>();
        if (service.DurationMinutes <= 0 || workingHour.ClosesAt <= workingHour.OpensAt)
        {
            return result;
        }

        var duration = TimeSpan.FromMinutes(service.DurationMinutes);
        var step = TimeSpan.FromMinutes(RoundUpToQuarter(service.DurationMinutes + _options.GapMinutes));

        for (var cursor = workingHour.OpensAt; cursor + duration <= workingHour.ClosesAt; cursor += step)
        {
            result.Add(date.ToDateTime(TimeOnly.FromTimeSpan(cursor)));
        }

        return result;
    }

    private static int RoundUpToQuarter(int minutes) => (int)(Math.Ceiling(minutes / 15.0) * 15);

    private static DateTime Normalize(DateTime value) =>
        new(value.Ticks - (value.Ticks % TimeSpan.TicksPerSecond), DateTimeKind.Utc);
}
