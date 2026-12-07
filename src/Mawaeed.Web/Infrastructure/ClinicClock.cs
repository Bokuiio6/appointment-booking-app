using Mawaeed.Web.Services;
using Microsoft.Extensions.Options;

namespace Mawaeed.Web.Infrastructure;

/// <summary>
/// كل المواعيد بتتخزن في الداتابيز بتوقيت UTC، وبتتعرض للمستخدم بتوقيت
/// العيادة. الكلاس ده هو المكان الوحيد اللي بيعمل التحويل ده.
/// </summary>
public class ClinicClock
{
    private readonly TimeProvider _timeProvider;

    public ClinicClock(IOptions<ScheduleOptions> options, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        Zone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);
    }

    public TimeZoneInfo Zone { get; }

    public DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    public DateTime ToLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public DateTime ToUtc(DateTime local) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Zone);

    public DateTime NowLocal() => ToLocal(UtcNow);

    public DateOnly Today() => DateOnly.FromDateTime(NowLocal());

    public (DateTime FromUtc, DateTime ToUtc) DayRangeUtc(DateOnly date)
    {
        var from = ToUtc(date.ToDateTime(TimeOnly.MinValue));
        var to = ToUtc(date.AddDays(1).ToDateTime(TimeOnly.MinValue));
        return (from, to);
    }
}
