using Mawaeed.Web.Data;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Services;
using Mawaeed.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Mawaeed.Web.Controllers;

public class HomeController : Controller
{
    private readonly SlotService _slots;
    private readonly ClinicClock _clock;
    private readonly AppDbContext _db;

    public HomeController(SlotService slots, ClinicClock clock, AppDbContext db)
    {
        _slots = slots;
        _clock = clock;
        _db = db;
    }

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var services = await _slots.GetActiveServicesAsync(ct);
        var today = _clock.Today();

        var model = new HomeViewModel
        {
            Services = services,
            Today = today,
            WorkingHours = await _db.WorkingHours.AsNoTracking()
                .OrderBy(w => w.Day == DayOfWeek.Saturday ? 0 : w.Day == DayOfWeek.Sunday ? 1 : (int)w.Day)
                .ToListAsync(ct)
        };

        if (services.Count > 0)
        {
            model.PrimaryService = services[0];
            var day = await _slots.GetDayAsync(services[0], today, ct);
            model.AvailableToday = day.AvailableCount;
            model.PreviewDays = await _slots.GetUpcomingDaysAsync(services[0], today, 4, ct);
            model.PreviewDay = day.AvailableCount > 0
                ? day
                : await _slots.GetDayAsync(services[0], model.PreviewDays.FirstOrDefault(d => d.AvailableCount > 0)?.Date ?? today, ct);

            if (day.AvailableCount > 0)
            {
                var first = day.Slots.First(s => s.Available);
                model.NextAvailableLabel = $"النهارده {first.TimeLabel}";
            }
            else
            {
                for (var i = 1; i <= 7; i++)
                {
                    var date = today.AddDays(i);
                    var next = await _slots.GetDayAsync(services[0], date, ct);
                    if (next.AvailableCount == 0)
                    {
                        continue;
                    }

                    var first = next.Slots.First(s => s.Available);
                    model.NextAvailableLabel = $"{Formats.Weekday(date)} {first.TimeLabel}";
                    break;
                }
            }
        }

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
