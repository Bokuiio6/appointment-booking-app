using System.Globalization;

namespace Mawaeed.Web.Infrastructure;

/// <summary>
/// تنسيق التواريخ والأوقات بالعربي مع أرقام لاتينية (زي ما الناس بتشوفها
/// في التقويمات المصرية: "٩:٣٠ ص" بتتكتب "9:30 ص").
/// </summary>
public static class Formats
{
    public static readonly CultureInfo Arabic =
        CultureInfo.GetCultureInfo("ar-EG-u-nu-latn");

    public static string Time(DateTime local) => local.ToString("h:mm tt", Arabic);

    public static string Time(TimeOnly time) => time.ToString("h:mm tt", Arabic);

    public static string DayMonth(DateOnly date) => date.ToString("d MMMM", Arabic);

    public static string FullDate(DateOnly date) => date.ToString("dddd d MMMM yyyy", Arabic);

    public static string Weekday(DateOnly date) => date.ToString("dddd", Arabic);

    public static string Month(DateOnly date) => date.ToString("MMMM", Arabic);

    public static string Money(decimal value) => value.ToString("#,##0", Arabic);

    public static string Duration(int minutes) => minutes switch
    {
        60 => "ساعة",
        < 60 => $"{minutes} دقيقة",
        _ => $"{minutes / 60} س {(minutes % 60 == 0 ? "" : (minutes % 60) + " د")}".Trim()
    };

    public static string StatusLabel(Models.BookingStatus status) => status switch
    {
        Models.BookingStatus.Confirmed => "مؤكد",
        Models.BookingStatus.Cancelled => "ملغي",
        _ => "قيد الانتظار"
    };

    public static string StatusCss(Models.BookingStatus status) => status switch
    {
        Models.BookingStatus.Confirmed => "confirmed",
        Models.BookingStatus.Cancelled => "cancelled",
        _ => "pending"
    };
}
