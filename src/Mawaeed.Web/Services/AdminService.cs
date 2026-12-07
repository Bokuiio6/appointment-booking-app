using Mawaeed.Web.Data;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Mawaeed.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Mawaeed.Web.Services;

public enum AdminActionResult
{
    Ok,
    NotFound,
    InvalidState
}

public class AdminService
{
    private readonly AppDbContext _db;
    private readonly ClinicClock _clock;

    public AdminService(AppDbContext db, ClinicClock clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<PagedResult<Booking>> QueryAsync(BookingFilter filter, CancellationToken ct = default)
    {
        var query = _db.Bookings.AsNoTracking().Include(b => b.Service).AsQueryable();

        if (filter.Date.HasValue)
        {
            var (fromUtc, toUtc) = _clock.DayRangeUtc(filter.Date.Value);
            query = query.Where(b => b.StartAtUtc >= fromUtc && b.StartAtUtc < toUtc);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(b => b.Status == filter.Status.Value);
        }

        if (filter.ServiceId.HasValue)
        {
            query = query.Where(b => b.ServiceId == filter.ServiceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var term = filter.Query.Trim();
            query = query.Where(b => b.CustomerName.Contains(term)
                                     || b.CustomerPhone.Contains(term)
                                     || b.Reference.Contains(term));
        }

        var total = await query.CountAsync(ct);

        var page = Math.Max(1, filter.Page);
        var pageSize = filter.PageSize <= 0 ? 12 : filter.PageSize;

        var items = await query
            .OrderBy(b => b.StartAtUtc)
            .ThenBy(b => b.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Booking>(items, total, page, pageSize);
    }

    public async Task<Booking?> GetAsync(int id, CancellationToken ct = default) =>
        await _db.Bookings.AsNoTracking().Include(b => b.Service).FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<int> CountPendingAsync(CancellationToken ct = default) =>
        _db.Bookings.CountAsync(b => b.Status == BookingStatus.Pending, ct);

    public async Task<AdminActionResult> ConfirmAsync(int id, CancellationToken ct = default)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (booking is null)
        {
            return AdminActionResult.NotFound;
        }

        if (booking.Status != BookingStatus.Pending)
        {
            return AdminActionResult.InvalidState;
        }

        booking.Status = BookingStatus.Confirmed;
        booking.UpdatedAtUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return AdminActionResult.Ok;
    }

    public async Task<AdminActionResult> CancelAsync(int id, CancellationToken ct = default)
    {
        var booking = await _db.Bookings.FirstOrDefaultAsync(b => b.Id == id, ct);
        if (booking is null)
        {
            return AdminActionResult.NotFound;
        }

        if (booking.Status == BookingStatus.Cancelled)
        {
            return AdminActionResult.InvalidState;
        }

        booking.Status = BookingStatus.Cancelled;
        booking.UpdatedAtUtc = _clock.UtcNow;
        await _db.SaveChangesAsync(ct);
        return AdminActionResult.Ok;
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync(CancellationToken ct = default)
    {
        var today = _clock.Today();
        var (fromUtc, toUtc) = _clock.DayRangeUtc(today);

        var todayBookings = await _db.Bookings.AsNoTracking()
            .Include(b => b.Service)
            .Where(b => b.StartAtUtc >= fromUtc && b.StartAtUtc < toUtc)
            .OrderBy(b => b.StartAtUtc)
            .ToListAsync(ct);

        var upcoming = await _db.Bookings.AsNoTracking()
            .Include(b => b.Service)
            .Where(b => b.StartAtUtc >= toUtc && b.Status != BookingStatus.Cancelled)
            .OrderBy(b => b.StartAtUtc)
            .Take(6)
            .ToListAsync(ct);

        var now = _clock.UtcNow;

        // SQLite مش بتدعم SUM على decimal، فبنجيب الأسعار ونجمعها في الذاكرة.
        var confirmedPrices = await _db.Bookings.AsNoTracking()
            .Where(b => b.StartAtUtc >= now && b.Status == BookingStatus.Confirmed)
            .Join(_db.Services, b => b.ServiceId, s => s.Id, (b, s) => s.Price)
            .ToListAsync(ct);

        var revenue = confirmedPrices.Sum();

        return new AdminDashboardViewModel
        {
            TodayTotal = todayBookings.Count(b => b.Status != BookingStatus.Cancelled),
            TodayConfirmed = todayBookings.Count(b => b.Status == BookingStatus.Confirmed),
            PendingTotal = await CountPendingAsync(ct),
            UpcomingRevenue = revenue,
            TodayBookings = todayBookings,
            UpcomingBookings = upcoming
        };
    }
}
