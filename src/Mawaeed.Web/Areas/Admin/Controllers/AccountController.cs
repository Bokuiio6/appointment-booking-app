using System.Security.Claims;
using Mawaeed.Web.Infrastructure;
using Mawaeed.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Mawaeed.Web.Areas.Admin.Controllers;

[Area("Admin")]
public class AccountController : Controller
{
    private readonly AdminCredentials _credentials;
    private readonly AdminOptions _options;

    public AccountController(AdminCredentials credentials, IOptions<AdminOptions> options)
    {
        _credentials = credentials;
        _options = options.Value;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null) =>
        View(new AdminLoginModel { ReturnUrl = returnUrl });

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AdminLoginModel model)
    {
        if (!_credentials.Verify(model.Username, model.Password))
        {
            ModelState.AddModelError(string.Empty, "اسم المستخدم أو كلمة المرور غير صحيحة");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, _options.Username),
            new(AdminPolicy.RoleClaim, AdminPolicy.AdminRole)
        };

        var identity = new ClaimsIdentity(claims, AdminPolicy.Scheme);
        await HttpContext.SignInAsync(AdminPolicy.Scheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
    }

    [HttpPost]
    [Authorize(Policy = AdminPolicy.Name)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AdminPolicy.Scheme);
        return RedirectToAction(nameof(Login));
    }
}
