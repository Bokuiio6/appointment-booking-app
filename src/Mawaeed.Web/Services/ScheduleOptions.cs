namespace Mawaeed.Web.Services;

public class ScheduleOptions
{
    public const string SectionName = "Schedule";

    /// <summary>توقيت العيادة المستخدم في العرض والحجز.</summary>
    public string TimeZoneId { get; set; } = "Africa/Cairo";

    /// <summary>فاصل بين المواعيد (بالدقايق) بيتضاف لمدة الخدمة.</summary>
    public int GapMinutes { get; set; } = 0;

    /// <summary>أقل مدة مسموح بيها قبل الموعد عشان المريض يلحق.</summary>
    public int MinLeadMinutes { get; set; } = 30;

    /// <summary>أقصى عدد أيام قدّام يقدر المريض يحجز فيها.</summary>
    public int BookingWindowDays { get; set; } = 21;

    /// <summary>عدد الأيام المعروضة في شريط الاختيار.</summary>
    public int VisibleDays { get; set; } = 14;
}
