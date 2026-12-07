using Mawaeed.Web.Data;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Mawaeed.Web.Services;

/// <summary>
/// المسؤول الوحيد عن إنشاء الحجوزات. التحقق على مرحلتين:
/// 1) تحقق منطقي (اسم، رقم، الموعد ضمن شبكة المواعيد ومش في الماضي).
/// 2) قيد فريد في الداتابيز بيمنع أي حجزين على نفس السلوت، وأي محاولة
///    تانية بترجع "الموعد اتحجز" بدل ما ترمي خطأ للمستخدم.
/// </summary>
public class BookingService
{
    private readonly AppDbContext _db;
    private readonly SlotService _slots;
    private readonly ClinicClock _clock;
    private readonly ScheduleOptions _options;

    public BookingService(
        AppDbContext db,
        SlotService slots,
        ClinicClock clock,
        IOptions<ScheduleOptions> options)
    {
        _db = db;
        _slots = slots;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<BookingResult> CreateAsync(BookingRequest request, CancellationToken ct = default)
    {
        var service = await _slots.GetActiveServiceAsync(request.ServiceId, ct);
        if (service is null)
        {
            return BookingResult.Fail(BookingOutcome.ServiceNotFound, "الخدمة المطلوبة غير متاحة");
        }

        var name = (request.CustomerName ?? string.Empty).Trim();
        if (name.Length < 3)
        {
            return BookingResult.Fail(BookingOutcome.ValidationFailed, "اكتب الاسم بالكامل (3 حروف على الأقل)");
        }

        if (name.Length > 120)
        {
            return BookingResult.Fail(BookingOutcome.ValidationFailed, "الاسم طويل جدًا");
        }

        if (!PhoneNumber.TryNormalize(request.CustomerPhone, out var phone))
        {
            return BookingResult.Fail(BookingOutcome.ValidationFailed, "رقم الموبايل مش صحيح، اكتبه زي 01012345678");
        }

        if (request.Date < _clock.Today())
        {
            return BookingResult.Fail(BookingOutcome.SlotInvalid, "مش ممكن تحجز في تاريخ قديم");
        }

        if (request.Date > _clock.Today().AddDays(_options.BookingWindowDays))
        {
            return BookingResult.Fail(
                BookingOutcome.SlotInvalid,
                $"الحجز متاح لحد {_options.BookingWindowDays} يوم قدّام بس");
        }

        var check = await _slots.CheckSlotAsync(service, request.Date, request.Slot, ct);
        if (!check.Ok)
        {
            var outcome = check.Problem == SlotProblem.Taken
                ? BookingOutcome.SlotTaken
                : BookingOutcome.SlotInvalid;

            return BookingResult.Fail(outcome, check.Error ?? "الموعد غير متاح");
        }

        var booking = new Booking
        {
            ServiceId = service.Id,
            CustomerName = name,
            CustomerPhone = phone,
            CustomerEmail = string.IsNullOrWhiteSpace(request.CustomerEmail) ? null : request.CustomerEmail.Trim(),
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            StartAtUtc = check.StartUtc,
            EndAtUtc = check.EndUtc,
            Status = BookingStatus.Pending,
            Reference = ReferenceCode.New(),
            CreatedAtUtc = _clock.UtcNow
        };

        _db.Bookings.Add(booking);

        try
        {
            await _db.SaveChangesAsync(ct);
            return BookingResult.Ok(booking);
        }
        catch (DbUpdateException ex) when (IsSlotConflict(ex))
        {
            // خسرنا السباق: حد تاني حجز نفس السلوت في نفس اللحظة.
            // الفهرس الفريد في الداتابيز هو اللي وقف الحجز التاني.
            _db.Entry(booking).State = EntityState.Detached;
            return BookingResult.Fail(
                BookingOutcome.SlotTaken,
                "الموعد ده اتحجز من حد تاني في نفس اللحظة، اختار موعد مختلف");
        }
    }

    public Task<Booking?> GetByReferenceAsync(string reference, CancellationToken ct = default) =>
        _db.Bookings.AsNoTracking()
            .Include(b => b.Service)
            .FirstOrDefaultAsync(b => b.Reference == reference, ct);

    /// <summary>
    /// بيتعرف على خطأ القيد الفريد الخاص بالسلوت تحديدًا (مش أي قيد فريد تاني
    /// زي كود الحجز)، عشان نحوّله لرسالة مفهومة بدل صفحة خطأ.
    /// </summary>
    public static bool IsSlotConflict(DbUpdateException exception) =>
        exception.InnerException is SqliteException sqlite
        && sqlite.SqliteExtendedErrorCode == 2067
        && (sqlite.Message.Contains("Bookings.StartAtUtc", StringComparison.Ordinal)
            || sqlite.Message.Contains("IX_Bookings_Service_Slot_Active", StringComparison.Ordinal));
}
