using Mawaeed.Web.Data;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ScheduleOptions>(builder.Configuration.GetSection(ScheduleOptions.SectionName));
builder.Services.Configure<AdminOptions>(builder.Configuration.GetSection(AdminOptions.SectionName));

var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=mawaeed.db";
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AdminCredentials>();
builder.Services.AddScoped<ClinicClock>();
builder.Services.AddScoped<SlotService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<AdminService>();

builder.Services
    .AddAuthentication(AdminPolicy.Scheme)
    .AddCookie(AdminPolicy.Scheme, options =>
    {
        options.Cookie.Name = "mawaeed.admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Admin/Account/Login";
        options.LogoutPath = "/Admin/Account/Logout";
        options.AccessDeniedPath = "/Admin/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AdminPolicy.Name, policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim(AdminPolicy.RoleClaim, AdminPolicy.AdminRole));
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

var arabicCulture = Formats.Arabic;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(arabicCulture),
    SupportedCultures = new[] { arabicCulture },
    SupportedUICultures = new[] { arabicCulture }
});

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    var slots = scope.ServiceProvider.GetRequiredService<SlotService>();
    var clock = scope.ServiceProvider.GetRequiredService<ClinicClock>();
    await DbSeeder.SeedAsync(db, slots, clock);
}

app.Run();

/// <summary>عشان تستخدمه مشروع الاختبارات (WebApplicationFactory).</summary>
public partial class Program
{
}
