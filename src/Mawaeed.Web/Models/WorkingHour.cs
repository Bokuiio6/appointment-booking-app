namespace Mawaeed.Web.Models;

/// <summary>مواعيد العمل الأسبوعية للعيادة (وقت محلي).</summary>
public class WorkingHour
{
    public int Id { get; set; }

    public DayOfWeek Day { get; set; }

    public bool IsOpen { get; set; }

    public TimeSpan OpensAt { get; set; }

    public TimeSpan ClosesAt { get; set; }
}
