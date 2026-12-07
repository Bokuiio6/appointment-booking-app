namespace Mawaeed.Web.Models;

public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    Cancelled = 2
}

/// <summary>حجز موعد لخدمة معينة في وقت محدد (يُخزَّن دائمًا بتوقيت UTC).</summary>
public class Booking
{
    public int Id { get; set; }

    public int ServiceId { get; set; }
    public Service? Service { get; set; }

    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? CustomerEmail { get; set; }
    public string? Notes { get; set; }

    /// <summary>بداية الموعد بتوقيت UTC.</summary>
    public DateTime StartAtUtc { get; set; }

    /// <summary>نهاية الموعد بتوقيت UTC.</summary>
    public DateTime EndAtUtc { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    /// <summary>كود قصير يستخدمه المريض لمتابعة حجزه.</summary>
    public string Reference { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }
}
