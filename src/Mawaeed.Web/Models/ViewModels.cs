using Mawaeed.Web.Models;

namespace Mawaeed.Web.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Mawaeed.Web.Models.Service> Services { get; set; } = Array.Empty<Mawaeed.Web.Models.Service>();
    public IReadOnlyList<Mawaeed.Web.Models.WorkingHour> WorkingHours { get; set; } = Array.Empty<Mawaeed.Web.Models.WorkingHour>();
    public int AvailableToday { get; set; }
    public DateOnly Today { get; set; }
    public string? NextAvailableLabel { get; set; }
    public Mawaeed.Web.Models.Service? PrimaryService { get; set; }
    public IReadOnlyList<DaySummary> PreviewDays { get; set; } = Array.Empty<DaySummary>();
    public Mawaeed.Web.Models.DayAvailability? PreviewDay { get; set; }
}

public record DaySummary(
    DateOnly Date,
    string Weekday,
    string DayNumber,
    string Month,
    int AvailableCount,
    bool IsClosed,
    string? ClosedReason,
    bool IsToday);

public class BookingPageViewModel
{
    public IReadOnlyList<Mawaeed.Web.Models.Service> Services { get; set; } = Array.Empty<Mawaeed.Web.Models.Service>();
    public Mawaeed.Web.Models.Service? SelectedService { get; set; }
    public DateOnly SelectedDate { get; set; }
    public IReadOnlyList<DaySummary> Days { get; set; } = Array.Empty<DaySummary>();
    public Mawaeed.Web.Models.DayAvailability? Day { get; set; }
    public string? SelectedSlot { get; set; }
    public BookingFormModel Form { get; set; } = new();
    public string? ErrorMessage { get; set; }
    public int WindowDays { get; set; } = 14;
}

public class BookingFormModel
{
    public int ServiceId { get; set; }

    /// <summary>التاريخ المحلي بصيغة yyyy-MM-dd.</summary>
    public string Date { get; set; } = string.Empty;

    /// <summary>وقت البداية المحلي بصيغة HH:mm.</summary>
    public string Slot { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "اكتب اسمك بالكامل")]
    [System.ComponentModel.DataAnnotations.StringLength(120, MinimumLength = 3, ErrorMessage = "الاسم لازم يكون بين 3 و120 حرف")]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "اكتب رقم الموبايل")]
    [System.ComponentModel.DataAnnotations.RegularExpression(@"^[0-9+\-\s()]{8,20}$", ErrorMessage = "رقم الموبايل مش صحيح")]
    public string Phone { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "الإيميل مش صحيح")]
    public string? Email { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(500, ErrorMessage = "الملاحظات طويلة جدًا")]
    public string? Notes { get; set; }
}

public class AdminDashboardViewModel
{
    public int TodayTotal { get; set; }
    public int TodayConfirmed { get; set; }
    public int PendingTotal { get; set; }
    public decimal UpcomingRevenue { get; set; }
    public IReadOnlyList<Mawaeed.Web.Models.Booking> TodayBookings { get; set; } = Array.Empty<Mawaeed.Web.Models.Booking>();
    public IReadOnlyList<Mawaeed.Web.Models.Booking> UpcomingBookings { get; set; } = Array.Empty<Mawaeed.Web.Models.Booking>();
}

public class AdminBookingsViewModel
{
    public PagedResult<Mawaeed.Web.Models.Booking> Result { get; set; } =
        new(Array.Empty<Mawaeed.Web.Models.Booking>(), 0, 1, 12);

    public Mawaeed.Web.Models.BookingFilter Filter { get; set; } = new();
    public IReadOnlyList<Mawaeed.Web.Models.Service> Services { get; set; } = Array.Empty<Mawaeed.Web.Models.Service>();
    public int PendingTotal { get; set; }
    public string FilterSummary { get; set; } = string.Empty;
}
