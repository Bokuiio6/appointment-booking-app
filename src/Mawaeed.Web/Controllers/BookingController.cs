using System.Globalization;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Mawaeed.Web.Services;
using Mawaeed.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Mawaeed.Web.Controllers;

public class BookingController : Controller
{
    private readonly SlotService _slots;
    private readonly BookingService _bookings;
    private readonly ClinicClock _clock;
    private readonly ScheduleOptions _options;

    public BookingController(
        SlotService slots,
        BookingService bookings,
        ClinicClock clock,
        IOptions<ScheduleOptions> options)
    {
        _slots = slots;
        _bookings = bookings;
        _clock = clock;
        _options = options.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? serviceId, string? date, string? slot, CancellationToken ct)
    {
        var model = await BuildPageAsync(serviceId, date, slot, ct);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(BookingFormModel form, CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(form.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            return await FailAsync(form, "اختار اليوم اللي تحجز فيه", ct);
        }

        if (!TimeOnly.TryParseExact(form.Slot, "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var slot))
        {
            return await FailAsync(form, "اختار موعد من المواعيد المعروضة", ct);
        }

        var request = new BookingRequest(
            form.ServiceId,
            date,
            slot,
            form.Name ?? string.Empty,
            form.Phone ?? string.Empty,
            form.Email,
            form.Notes);

        var result = await _bookings.CreateAsync(request, ct);

        if (!result.Succeeded)
        {
            return await FailAsync(form, result.Error ?? "مش قادرين نحفظ الحجز، جرب تاني", ct);
        }

        return RedirectToAction(nameof(Confirmation), new { reference = result.Booking!.Reference });
    }

    [HttpGet]
    public async Task<IActionResult> Confirmation(string reference, CancellationToken ct)
    {
        var booking = await _bookings.GetByReferenceAsync(reference, ct);
        if (booking is null)
        {
            return NotFound();
        }

        ViewData["LocalStart"] = _clock.ToLocal(booking.StartAtUtc);
        ViewData["LocalEnd"] = _clock.ToLocal(booking.EndAtUtc);
        return View(booking);
    }

    /// <summary>ملف تقويم (.ics) عشان المريض يضيف الموعد على موبايله.</summary>
    [HttpGet]
    public async Task<IActionResult> Calendar(string reference, CancellationToken ct)
    {
        var booking = await _bookings.GetByReferenceAsync(reference, ct);
        if (booking is null)
        {
            return NotFound();
        }

        var title = $"موعد في عيادة النور - {booking.Service?.Name}";
        var body = string.Join("\r\n", new[]
        {
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            "PRODID:-//Mawaeed//Booking//AR",
            "CALSCALE:GREGORIAN",
            "BEGIN:VEVENT",
            $"UID:{booking.Reference}@mawaeed",
            $"DTSTAMP:{DateTime.UtcNow:yyyyMMddTHHmmssZ}",
            $"DTSTART:{booking.StartAtUtc:yyyyMMddTHHmmssZ}",
            $"DTEND:{booking.EndAtUtc:yyyyMMddTHHmmssZ}",
            $"SUMMARY:{title}",
            $"DESCRIPTION:كود الحجز {booking.Reference}",
            "LOCATION:عيادة النور - 12 شارع الجمهورية",
            "END:VEVENT",
            "END:VCALENDAR"
        });

        return File(System.Text.Encoding.UTF8.GetBytes(body), "text/calendar", $"mawaeed-{booking.Reference}.ics");
    }

    private async Task<IActionResult> FailAsync(BookingFormModel form, string error, CancellationToken ct)
    {
        var model = await BuildPageAsync(form.ServiceId, form.Date, form.Slot, ct);
        model.ErrorMessage = error;
        model.Form = form;
        return View(model);
    }

    private async Task<BookingPageViewModel> BuildPageAsync(
        int? serviceId,
        string? date,
        string? slot,
        CancellationToken ct)
    {
        var services = await _slots.GetActiveServicesAsync(ct);
        var model = new BookingPageViewModel
        {
            Services = services,
            WindowDays = _options.VisibleDays,
            SelectedDate = _clock.Today()
        };

        if (services.Count == 0)
        {
            return model;
        }

        var service = services.FirstOrDefault(s => s.Id == serviceId) ?? services[0];
        model.SelectedService = service;

        var today = _clock.Today();
        var days = await _slots.GetUpcomingDaysAsync(service, today, _options.VisibleDays, ct);
        model.Days = days;

        DateOnly selected;
        if (DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var parsed)
            && parsed >= today
            && parsed < today.AddDays(_options.VisibleDays))
        {
            selected = parsed;
        }
        else
        {
            selected = days.FirstOrDefault(d => d.AvailableCount > 0)?.Date ?? today;
        }

        model.SelectedDate = selected;
        var day = await _slots.GetDayAsync(service, selected, ct);
        model.Day = day;

        if (!string.IsNullOrWhiteSpace(slot)
            && day.Slots.Any(s => s.Available && s.StartLocal == slot))
        {
            model.SelectedSlot = slot;
        }

        model.Form = new BookingFormModel
        {
            ServiceId = service.Id,
            Date = selected.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            Slot = model.SelectedSlot ?? string.Empty
        };

        return model;
    }
}
