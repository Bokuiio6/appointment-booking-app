using System.ComponentModel.DataAnnotations;

namespace Mawaeed.Web.Models;

/// <summary>خدمة طبية معروضة في العيادة (كشف، استشارة، جلسة...).</summary>
public class Service
{
    public int Id { get; set; }

    [MaxLength(60)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(240)]
    public string ShortDescription { get; set; } = string.Empty;

    /// <summary>مدة الموعد بالدقائق.</summary>
    public int DurationMinutes { get; set; }

    /// <summary>سعر الخدمة بالجنيه المصري.</summary>
    public decimal Price { get; set; }

    /// <summary>مفتاح أيقونة البطاقة في الواجهة.</summary>
    [MaxLength(24)]
    public string Icon { get; set; } = "stethoscope";

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public List<Booking> Bookings { get; set; } = new();
}
