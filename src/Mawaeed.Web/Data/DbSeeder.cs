using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Mawaeed.Web.Services;
using Microsoft.EntityFrameworkCore;

namespace Mawaeed.Web.Data;

/// <summary>
/// بيانات البداية: خدمات العيادة، مواعيد العمل، وحجوزات حقيقية الشكل على
/// الأيام الجاية عشان النظام يبان شغال من أول تشغيل.
/// </summary>
public static class DbSeeder
{
    private static readonly string[] PatientNames =
    {
        "مصطفى عبد الرحمن", "سارة فؤاد", "أحمد الشريف", "منة الله سامي",
        "كريم حجازي", "هدى مصطفى", "يوسف عادل", "نهى إبراهيم",
        "عمر خالد", "مي عبد الله", "طارق سليم", "رانيا وجدي",
        "شريف الجندي", "دعاء فتحي", "حسام الدين مصطفى", "نور الهدى علي"
    };

    private static readonly string[] NotesPool =
    {
        "", "", "", "متابعة نتايج تحاليل", "ألم في الركبة من أسبوع",
        "عايز استشارة عن النظام الغذائي", "", "بياخد دوا ضغط",
        "حساسية موسمية", ""
    };

    public static async Task SeedAsync(
        AppDbContext db,
        SlotService slots,
        ClinicClock clock,
        CancellationToken ct = default)
    {
        if (await db.Services.AnyAsync(ct))
        {
            return;
        }

        var services = new List<Service>
        {
            new()
            {
                Slug = "general-checkup", Name = "كشف عام",
                ShortDescription = "فحص شامل ومراجعة الأعراض مع خطة علاج واضحة",
                DurationMinutes = 30, Price = 250m, Icon = "stethoscope", SortOrder = 1
            },
            new()
            {
                Slug = "pediatrics", Name = "استشارة أطفال",
                ShortDescription = "متابعة نمو الطفل والتطعيمات والأمراض الشائعة",
                DurationMinutes = 30, Price = 300m, Icon = "child", SortOrder = 2
            },
            new()
            {
                Slug = "physiotherapy", Name = "جلسة علاج طبيعي",
                ShortDescription = "تأهيل للعضلات والمفاصل بعد الإصابات والعمليات",
                DurationMinutes = 45, Price = 400m, Icon = "activity", SortOrder = 3
            },
            new()
            {
                Slug = "nutrition", Name = "استشارة تغذية",
                ShortDescription = "برنامج غذائي مبني على حالتك وتحاليلك",
                DurationMinutes = 30, Price = 350m, Icon = "leaf", SortOrder = 4
            },
            new()
            {
                Slug = "follow-up", Name = "متابعة",
                ShortDescription = "مراجعة سريعة بعد الكشف أو بعد التحاليل",
                DurationMinutes = 20, Price = 150m, Icon = "repeat", SortOrder = 5
            }
        };

        db.Services.AddRange(services);

        var openDay = new TimeSpan(9, 0, 0);
        var closeDay = new TimeSpan(17, 0, 0);
        var saturdayOpen = new TimeSpan(10, 0, 0);
        var saturdayClose = new TimeSpan(16, 0, 0);

        foreach (var day in Enum.GetValues<DayOfWeek>())
        {
            var isFriday = day == DayOfWeek.Friday;
            var isSaturday = day == DayOfWeek.Saturday;

            db.WorkingHours.Add(new WorkingHour
            {
                Day = day,
                IsOpen = !isFriday,
                OpensAt = isSaturday ? saturdayOpen : openDay,
                ClosesAt = isSaturday ? saturdayClose : closeDay
            });
        }

        await db.SaveChangesAsync(ct);

        var today = clock.Today();
        var workingHours = await db.WorkingHours.ToDictionaryAsync(w => w.Day, ct);
        var random = new Random(20261207);
        var bookings = new List<Booking>();
        var nameIndex = 0;

        for (var offset = 0; offset <= 12; offset++)
        {
            var date = today.AddDays(offset);
            if (!workingHours.TryGetValue(date.DayOfWeek, out var workingHour) || !workingHour.IsOpen)
            {
                continue;
            }

            foreach (var service in services)
            {
                var starts = slots.BuildStartTimes(service, workingHour, date);
                if (starts.Count == 0)
                {
                    continue;
                }

                // الأيام القريبة بتاخد حجوزات أكتر، فالشكل يبان طبيعي.
                var density = offset switch
                {
                    0 => 0.45,
                    <= 2 => 0.35,
                    <= 5 => 0.25,
                    _ => 0.15
                };

                foreach (var startLocal in starts)
                {
                    if (random.NextDouble() > density)
                    {
                        continue;
                    }

                    var startUtc = clock.ToUtc(startLocal);
                    var isPast = startUtc < clock.UtcNow;
                    var roll = random.NextDouble();

                    var status = isPast
                        ? (roll < 0.08 ? BookingStatus.Cancelled : BookingStatus.Confirmed)
                        : roll switch
                        {
                            < 0.12 => BookingStatus.Cancelled,
                            < 0.55 => BookingStatus.Confirmed,
                            _ => BookingStatus.Pending
                        };

                    bookings.Add(new Booking
                    {
                        ServiceId = service.Id,
                        CustomerName = PatientNames[nameIndex++ % PatientNames.Length],
                        CustomerPhone = $"010{random.Next(10000000, 99999999)}",
                        Notes = NotesPool[random.Next(NotesPool.Length)],
                        StartAtUtc = startUtc,
                        EndAtUtc = startUtc.AddMinutes(service.DurationMinutes),
                        Status = status,
                        Reference = ReferenceCode.New(),
                        CreatedAtUtc = clock.UtcNow.AddDays(-random.Next(1, 6)).AddHours(-random.Next(0, 8))
                    });
                }
            }
        }

        db.Bookings.AddRange(bookings);
        await db.SaveChangesAsync(ct);
    }
}
