using System.Globalization;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Mawaeed.Web.Services;
using Mawaeed.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mawaeed.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = AdminPolicy.Name)]
public class BookingsController : Controller
{
    private readonly AdminService _admin;
    private readonly SlotService _slots;

    public BookingsController(AdminService admin, SlotService slots)
    {
        _admin = admin;
        _slots = slots;
    }

    public async Task<IActionResult> Index(
        string? date,
        string? status,
        int? serviceId,
        string? q,
        int page = 1,
        CancellationToken ct = default)
    {
        var filter = BuildFilter(date, status, serviceId, q, page);

        var model = new AdminBookingsViewModel
        {
            Filter = filter,
            Result = await _admin.QueryAsync(filter, ct),
            Services = await _slots.GetActiveServicesAsync(ct),
            PendingTotal = await _admin.CountPendingAsync(ct),
            FilterSummary = BuildSummary(filter)
        };

        return View(model);
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var booking = await _admin.GetAsync(id, ct);
        if (booking is null)
        {
            return NotFound();
        }

        return View(booking);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Confirm(
        int id,
        string? date,
        string? status,
        int? serviceId,
        string? q,
        int page = 1,
        CancellationToken ct = default)
    {
        var result = await _admin.ConfirmAsync(id, ct);
        TempData["AdminMessage"] = result switch
        {
            AdminActionResult.Ok => "تم تأكيد الحجز",
            AdminActionResult.InvalidState => "الحجز ده مش في حالة تسمح بالتأكيد",
            _ => "الحجز غير موجود"
        };
        TempData["AdminMessageKind"] = result == AdminActionResult.Ok ? "success" : "warning";

        return RedirectToAction(nameof(Index), new { date, status, serviceId, q, page });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(
        int id,
        string? date,
        string? status,
        int? serviceId,
        string? q,
        int page = 1,
        CancellationToken ct = default)
    {
        var result = await _admin.CancelAsync(id, ct);
        TempData["AdminMessage"] = result switch
        {
            AdminActionResult.Ok => "تم إلغاء الحجز، والموعد رجع متاح للمرضى",
            AdminActionResult.InvalidState => "الحجز ملغي بالفعل",
            _ => "الحجز غير موجود"
        };
        TempData["AdminMessageKind"] = result == AdminActionResult.Ok ? "success" : "warning";

        return RedirectToAction(nameof(Index), new { date, status, serviceId, q, page });
    }

    private static BookingFilter BuildFilter(string? date, string? status, int? serviceId, string? q, int page)
    {
        var filter = new BookingFilter { Page = page };

        if (DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            filter.Date = parsed;
        }

        if (Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            filter.Status = parsedStatus;
        }

        filter.ServiceId = serviceId;
        filter.Query = string.IsNullOrWhiteSpace(q) ? null : q.Trim();
        return filter;
    }

    private static string BuildSummary(BookingFilter filter)
    {
        var parts = new List<string>();

        if (filter.Date.HasValue)
        {
            parts.Add(Formats.FullDate(filter.Date.Value));
        }

        if (filter.Status.HasValue)
        {
            parts.Add(Formats.StatusLabel(filter.Status.Value));
        }

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            parts.Add($"بحث: {filter.Query}");
        }

        return parts.Count == 0 ? "كل الحجوزات" : string.Join(" · ", parts);
    }
}
