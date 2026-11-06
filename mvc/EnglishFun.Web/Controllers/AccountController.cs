using System.Security.Claims;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Controllers;

public class AccountController(AppDbContext db, IConfiguration config, IWebHostEnvironment environment) : Controller
{
    private async Task SignInAsync(AppUser user)
    {
        var identity = new ClaimsIdentity([new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.Name), new(ClaimTypes.Role, user.Role)], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = false });
    }
    [HttpGet] public IActionResult Login(string? returnUrl) => View(new LoginInput { ReturnUrl = returnUrl });
    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid) return View(input);
        var email = input.Email.Trim().ToLowerInvariant(); var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (user == null || new PasswordHasher<AppUser>().VerifyHashedPassword(user, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed) { ModelState.AddModelError("", "Email hoặc mật khẩu không đúng."); return View(input); }
        await SignInAsync(user); return Url.IsLocalUrl(input.ReturnUrl) ? LocalRedirect(input.ReturnUrl!) : RedirectToAction("Index", "Dashboard");
    }
    [HttpGet] public IActionResult Register() => View(new RegisterInput());
    [HttpPost, EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (!ModelState.IsValid) return View(input); var email = input.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email)) { ModelState.AddModelError("", "Email đã được sử dụng."); return View(input); }
        var user = new AppUser { Name = input.Name.Trim(), Email = email }; user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, input.Password); db.Users.Add(user);
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { ModelState.AddModelError("", "Không thể tạo tài khoản. Email có thể đã được sử dụng."); return View(input); }
        await SignInAsync(user); return RedirectToAction("Index", "Dashboard");
    }
    [HttpPost] public async Task<IActionResult> Logout() { await HttpContext.SignOutAsync(); return RedirectToAction("Index", "Home"); }
    [HttpPost]
    public async Task<IActionResult> Demo(string role = "Student")
    {
        if (!environment.IsDevelopment() || !config.GetValue<bool>("Database:Demo") || config["Database:Provider"] != "Sqlite") return NotFound();
        var email = role == "Admin" ? "admin@demo.local" : "student@demo.local"; var user = await db.Users.SingleAsync(u => u.Email == email); await SignInAsync(user); return RedirectToAction("Index", "Dashboard");
    }
    public IActionResult Denied() { Response.StatusCode = 403; return View(); }
}
