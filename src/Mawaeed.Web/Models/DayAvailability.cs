namespace Mawaeed.Web.Models;

public record SlotView(
    DateTime StartUtc,
    string StartLocal,
    string TimeLabel,
    string EndLabel,
    bool Available,
    bool IsPast);

/// <summary>المواعيد المتاحة في يوم واحد لخدمة واحدة.</summary>
public class DayAvailability
{
    public DateOnly Date { get; set; }
    public bool IsClosed { get; set; }
    public string? ClosedReason { get; set; }
    public List<SlotView> Slots { get; set; } = new();

    public int AvailableCount => Slots.Count(s => s.Available);

    public static DayAvailability Closed(DateOnly date, string reason) => new()
    {
        Date = date,
        IsClosed = true,
        ClosedReason = reason
    };
}
