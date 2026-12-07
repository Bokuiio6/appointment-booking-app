# مواعيد — نظام حجز مواعيد للعيادات (ASP.NET Core MVC)

> تطبيق ويب كامل بالعربي (RTL) لحجز مواعيد العيادة أونلاين: المريض يختار الخدمة واليوم والوقت،
> والسيرفر يتأكد من الموعد ويقفله باسمه، ومستحيل يحصل حجزين على نفس السلوت — القيد ده مفروض
> في قاعدة البيانات نفسها مش في الواجهة.

**A full-stack Arabic (RTL) appointment booking app for clinics**, built with ASP.NET Core MVC,
Entity Framework Core and SQLite. Patients pick a service, a day and a time slot; the server
validates the request and a **partial unique index in the database** makes double booking
impossible. The staff area lists every booking with day/status filters and lets the clinic
confirm or cancel.

![صفحة الحجز](docs/screenshots/02-booking.png)

---

## المميزات (العربي)

- **صفحة حجز للمريض**: اختيار الخدمة ← اليوم ← الموعد، مع عرض عدد المواعيد المتاحة في كل يوم.
- **توليد المواعيد من مواعيد العمل**: شبكة المواعيد بتتحسب من ساعات عمل العيادة + مدة الخدمة،
  والمواعيد المحجوزة واللي عدّت بتختفي تلقائيًا.
- **تحقق على السيرفر مش في الواجهة بس**: الموعد لازم يكون من شبكة مواعيد الخدمة، مش في الماضي،
  وجوه نافذة الحجز (21 يوم)، ومش محجوز.
- **منع الحجز المزدوج في الداتابيز**: فهرس فريد جزئي `(ServiceId, StartAtUtc) WHERE Status <> 2`،
  فأي محاولة تانية على نفس السلوت بترجع رسالة مفهومة بدل ما تتحفظ.
- **لوحة تحكم محمية**: تسجيل دخول بكوكي + باسورد متخزن هاش PBKDF2، جدول حجوزات مع فلترة
  (اليوم / الحالة / الخدمة / بحث بالاسم أو الموبايل أو الكود)، وتأكيد أو إلغاء.
- **كود حجز قصير + ملف تقويم (.ics)** يقدر المريض يضيف الموعد بيه على موبايله.
- **توقيت العيادة**: كل المواعيد بتتخزن UTC وبتتعرض بتوقيت القاهرة (`Africa/Cairo`).
- **واجهة عربية RTL** بخط Cairo، متجاوبة على الموبايل، بدون أي مكتبة UI خارجية.
- **بيانات بداية واقعية** (5 خدمات + مواعيد عمل + حجوزات على الأسبوعين الجايين) عشان النظام
  يبان شغال من أول تشغيل.
- **20 اختبار xUnit** بتشتغل على نفس ميجريشن الإنتاج، منهم اختبار بيحاول يضرب الفهرس الفريد
  مباشرة واختبار 8 طلبات متزامنة على نفس السلوت.

## Features (English)

- Patient booking flow (service → day → slot) with per-day availability counts.
- Slots generated from clinic working hours + service duration; booked and past slots disappear.
- Server-side validation: the slot must exist in the service grid, be in the future, inside the
  booking window, and not taken.
- **Double-booking prevention enforced by a partial unique index** in SQLite, not only in code.
- Cookie-authenticated admin area (PBKDF2 password hash) with filters by day, status and service,
  plus search, pagination, confirm and cancel actions.
- Short booking reference and an `.ics` download so the patient can add the appointment.
- All times stored in UTC, displayed in the clinic timezone.
- Arabic RTL UI with locally hosted Cairo font, responsive, no UI framework.
- Realistic seed data on first run.
- 20 xUnit tests running against the real EF Core migration.

---

## تشغيل المشروع

```bash
# 1) .NET 8 SDK مطلوب
dotnet --version

# 2) استعادة الحزم
dotnet restore

# 3) تطبيق الميجريشن (يُنشئ ملف mawaeed.db) — بيحصل تلقائيًا عند أول تشغيل كذلك
dotnet ef database update --project src/Mawaeed.Web --startup-project src/Mawaeed.Web

# 4) تشغيل التطبيق
dotnet run --project src/Mawaeed.Web
```

ثم افتح <http://localhost:5080> (أو البورت اللي يظهر في الطرفية).

**دخول لوحة التحكم**: <http://localhost:5080/Admin>

- اسم المستخدم: `admin`
- كلمة المرور: `Mawaeed@2026`

> الباسورد متخزن في `appsettings.json` كهاش PBKDF2-SHA256 مع ملح (120,000 دورة)، مش نص صريح.
> في مشروع إنتاج حقيقي يُستبدل ده بـ ASP.NET Core Identity أو Azure Key Vault / User Secrets.

### Running it (English)

```bash
dotnet restore
dotnet ef database update --project src/Mawaeed.Web --startup-project src/Mawaeed.Web
dotnet run --project src/Mawaeed.Web
```

Admin area: `/Admin` — user `admin`, password `Mawaeed@2026` (PBKDF2 hash in `appsettings.json`).

---

## الاختبارات

```bash
dotnet test
```

```
Passed!  - Failed: 0, Passed: 20, Skipped: 0, Total: 20
```

أهم الاختبارات في `tests/Mawaeed.Tests`:

| الاختبار | اللي بيثبته |
| --- | --- |
| `SecondBookingForSameSlot_IsRejected` | الحجز التاني على نفس السلوت مرفوض ورسالته مفهومة |
| `DatabaseItself_RejectsDuplicateActiveBooking` | الإدخال المباشر في الداتابيز (من غير الخدمة) بيفشل بسبب الفهرس الفريد |
| `PartialUniqueIndex_ExistsInTheDatabaseSchema` | الفهرس موجود فعلاً بـ `UNIQUE` و `WHERE` في `sqlite_master` |
| `ConcurrentRequestsForSameSlot_OnlyOneWins` | 8 طلبات متزامنة على نفس السلوت: واحد بس بينجح |
| `CancelledBooking_FreesTheSlotForSomeoneElse` | إلغاء الحجز بيرجّع السلوت متاح تاني |
| `SlotServiceTests` | شبكة المواعيد، إغلاق الجمعة، الأيام المقفولة، المواعيد اللي عدّت |
| `BookingValidationTests` | الاسم والموبايل والتاريخ وحدود نافذة الحجز |

---

## إزاي منع الحجز المزدوج شغال؟

1. **شبكة مواعيد واحدة للعرض والتحقق**: `SlotService.BuildStartTimes` بتبني بدايات المواعيد من
   ساعات عمل اليوم + مدة الخدمة، ونفس الدالة هي اللي بيتحقق بيها السيرفر وقت الحفظ، فمفيش فرق
   بين اللي الواجهة بتعرضه واللي السيرفر بيقبله.
2. **تحقق قبل الحفظ**: `BookingService.CreateAsync` بيتأكد من الخدمة، الاسم، الموبايل، إن الموعد
   من الشبكة، مش في الماضي، جوه النافذة، ومش محجوز.
3. **القيد النهائي في الداتابيز**: فهرس فريد جزئي

   ```sql
   CREATE UNIQUE INDEX "IX_Bookings_Service_Slot_Active"
   ON "Bookings" ("ServiceId", "StartAtUtc")
   WHERE "Status" <> 2;   -- 2 = ملغي
   ```

   لو اتنين ضغطوا "تأكيد" في نفس اللحظة، واحد بس بيتحفظ والتاني بياخد `DbUpdateException`
   بترجع له رسالة «الموعد ده اتحجز من حد تاني».
4. **الإلغاء بيرجّع السلوت**: الحجز الملغي خارج الفهرس (بسبب شرط `WHERE`)، فالسلوت يبقى متاح تاني
   من غير ما نمسح أي بيانات.

## بنية المشروع

```
mawaeed/
├── src/Mawaeed.Web/
│   ├── Areas/Admin/            # لوحة التحكم (Account / Dashboard / Bookings)
│   ├── Controllers/            # HomeController, BookingController
│   ├── Data/                   # AppDbContext, Migrations, DbSeeder
│   ├── Infrastructure/         # ClinicClock, Formats, PhoneNumber, AdminCredentials, Icons
│   ├── Models/                 # Service, Booking, WorkingHour, ClosedDay, ViewModels
│   ├── Services/               # SlotService, BookingService, AdminService
│   ├── Views/                  # واجهة المريض (RTL)
│   └── wwwroot/                # CSS + JS + خط Cairo محلي
└── tests/Mawaeed.Tests/        # 20 اختبار xUnit
```

## الإعدادات (`appsettings.json`)

| المفتاح | المعنى |
| --- | --- |
| `Schedule:TimeZoneId` | توقيت العيادة المستخدم في العرض والحجز (`Africa/Cairo`) |
| `Schedule:MinLeadMinutes` | أقل مدة قبل الموعد (30 دقيقة) |
| `Schedule:BookingWindowDays` | أقصى مدة قدّام للحجز (21 يوم) |
| `Schedule:VisibleDays` | عدد الأيام المعروضة في شريط الاختيار (14) |
| `Admin:Username` / `PasswordHash` / `PasswordSalt` | بيانات دخول لوحة التحكم |

## خطوات ممكنة بعد كده

- إشعارات SMS/واتساب للمريض (تأكيد وتذكير).
- تسجيل دخول للمريض ومتابعة/إلغاء حجزه بكود الحجز.
- تعدد الأطباء والغرف، وسعة أكبر من موعد واحد في نفس الوقت.
- تصدير الحجوزات CSV وطباعة جدول اليوم.

---

## Screenshots

| صفحة الحجز | اختيار الموعد | لوحة التحكم |
| --- | --- | --- |
| ![](docs/screenshots/02-booking.png) | ![](docs/screenshots/03-booking-slot.png) | ![](docs/screenshots/04-admin-bookings.png) |

| الصفحة الرئيسية | تأكيد الحجز | الموبايل |
| --- | --- | --- |
| ![](docs/screenshots/01-home.png) | ![](docs/screenshots/07-confirmation.png) | ![](docs/screenshots/06-mobile-booking.png) |

## License

مشروع شخصي للعرض في معرض الأعمال — استخدمه كما تحب.
