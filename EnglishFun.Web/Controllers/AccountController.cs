using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnglishFun.Web.Controllers;

public class AccountController(
    AppDbContext db,
    IConfiguration config,
    IWebHostEnvironment environment,
    IAuthMailService mailService,
    TimeProvider clock,
    ILogger<AccountController> logger
) : Controller
{
    private async Task SignInAsync(AppUser user)
    {
        // Safely provision AccountSecurity for legacy or new users
        var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
        if (sec == null)
        {
            sec = new AccountSecurity
            {
                UserId = user.Id,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                UpdatedAt = DateTime.UtcNow
            };
            db.AccountSecurities.Add(sec);
            await db.SaveChangesAsync();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role),
            new("SecurityStamp", sec.SecurityStamp)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        var authProps = new AuthenticationProperties { IsPersistent = false };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProps);
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        return View(new LoginInput { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var email = input.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);

        if (user == null || new PasswordHasher<AppUser>().VerifyHashedPassword(user, user.PasswordHash, input.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
            return View(input);
        }

        await SignInAsync(user);

        if (Url.IsLocalUrl(input.ReturnUrl))
        {
            return LocalRedirect(input.ReturnUrl!);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterInput());
    }

    [HttpPost]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> Register(RegisterInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var email = input.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            ModelState.AddModelError("", "Email đã được sử dụng.");
            return View(input);
        }

        var user = new AppUser
        {
            Name = input.Name.Trim(),
            Email = email
        };

        user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, input.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Không thể tạo tài khoản. Email có thể đã được sử dụng.");
            return View(input);
        }

        await SignInAsync(user);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Demo(string role = "Student")
    {
        if (!environment.IsDevelopment()
            || !config.GetValue<bool>("Database:Demo")
            || config["Database:Provider"] != "Sqlite")
        {
            return NotFound();
        }

        var email = role == "Admin" ? "admin@demo.local" : "student@demo.local";
        var user = await db.Users.SingleAsync(u => u.Email == email);

        await SignInAsync(user);
        return RedirectToAction("Index", "Dashboard");
    }

    public IActionResult Denied()
    {
        Response.StatusCode = 403;
        return View();
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordInputModel());
    }

    [HttpPost]
    [EnableRateLimiting("auth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var email = input.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);

        if (user != null)
        {
            var rawBytes = RandomNumberGenerator.GetBytes(32);
            var rawToken = Convert.ToHexString(rawBytes).ToLowerInvariant();
            var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();

            var now = clock.GetUtcNow().UtcDateTime;

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity
                {
                    UserId = user.Id,
                    SecurityStamp = Guid.NewGuid().ToString("N"),
                    UpdatedAt = now
                };
                db.AccountSecurities.Add(sec);
            }

            var resetToken = new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = tokenHash,
                SecurityStampAtIssue = sec.SecurityStamp,
                CreatedAt = now,
                ExpiresAt = now.AddMinutes(30),
                UsedAt = null
            };

            db.PasswordResetTokens.Add(resetToken);
            try
            {
                await db.SaveChangesAsync();

                var trustedOrigin = UrlSecurityHelper.GetTrustedPublicOrigin(config, environment);
                var resetUrl = $"{trustedOrigin}/Account/ResetPassword?token={Uri.EscapeDataString(rawToken)}";

                var dispatch = await mailService.SendPasswordResetEmailAsync(user.Email, resetUrl);
                if (!dispatch.Success)
                {
                    resetToken.UsedAt = now;
                    await db.SaveChangesAsync();
                }
            }
            catch (Exception ex)
            {
                logger.LogError("Lỗi xảy ra trong quá trình tạo liên kết đặt lại mật khẩu: {ErrorType}.", ex.GetType().Name);
            }
        }

        // Generic response regardless of email existence to prevent user enumeration
        return View("ForgotPasswordConfirmation");
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResetPassword(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            ViewBag.ErrorMessage = "Đường dẫn đặt lại mật khẩu không hợp lệ.";
            return View(new ResetPasswordInputModel());
        }

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()))).ToLowerInvariant();
        var tokenEntity = await db.PasswordResetTokens.SingleOrDefaultAsync(t => t.TokenHash == tokenHash);
        var now = clock.GetUtcNow().UtcDateTime;

        if (tokenEntity == null || tokenEntity.UsedAt != null || tokenEntity.ExpiresAt <= now)
        {
            ViewBag.ErrorMessage = "Liên kết đặt lại mật khẩu không hợp lệ, đã được sử dụng hoặc đã hết hạn (thời hạn 30 phút).";
            return View(new ResetPasswordInputModel { Token = token });
        }

        var sec = await db.AccountSecurities.AsNoTracking().SingleOrDefaultAsync(s => s.UserId == tokenEntity.UserId);
        if (sec == null || string.IsNullOrEmpty(tokenEntity.SecurityStampAtIssue) || tokenEntity.SecurityStampAtIssue != sec.SecurityStamp)
        {
            ViewBag.ErrorMessage = "Liên kết đặt lại mật khẩu không hợp lệ, đã được sử dụng hoặc đã hết hạn (thời hạn 30 phút).";
            return View(new ResetPasswordInputModel { Token = token });
        }

        return View(new ResetPasswordInputModel { Token = token });
    }

    [HttpPost]
    [EnableRateLimiting("auth")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ResetPassword(ResetPasswordInputModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        if (string.IsNullOrWhiteSpace(input.Token))
        {
            ModelState.AddModelError("", "Mã liên kết không hợp lệ.");
            return View(input);
        }

        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input.Token.Trim()))).ToLowerInvariant();
        var now = clock.GetUtcNow().UtcDateTime;

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            var tokenEntity = await db.PasswordResetTokens.SingleOrDefaultAsync(t => t.TokenHash == tokenHash);
            if (tokenEntity == null || tokenEntity.UsedAt != null || tokenEntity.ExpiresAt <= now)
            {
                await tx.RollbackAsync();
                ViewBag.ErrorMessage = "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                ModelState.AddModelError("", "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
                return View(input);
            }

            var user = await db.Users.SingleOrDefaultAsync(u => u.Id == tokenEntity.UserId);
            if (user == null)
            {
                await tx.RollbackAsync();
                ModelState.AddModelError("", "Không tìm thấy tài khoản người dùng.");
                return View(input);
            }

            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null || string.IsNullOrEmpty(tokenEntity.SecurityStampAtIssue) || tokenEntity.SecurityStampAtIssue != sec.SecurityStamp)
            {
                await tx.RollbackAsync();
                ViewBag.ErrorMessage = "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                ModelState.AddModelError("", "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
                return View(input);
            }

            tokenEntity.UsedAt = now;

            user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, input.Password);
            user.Version = Guid.NewGuid();

            // Rotate security stamp to invalidate all existing sessions and stale tokens
            sec.SecurityStamp = Guid.NewGuid().ToString("N");
            sec.UpdatedAt = now;

            // Atomically revoke all outstanding reset tokens for this user
            var outstandingTokens = await db.PasswordResetTokens
                .Where(t => t.UserId == user.Id && t.UsedAt == null)
                .ToListAsync();
            foreach (var t in outstandingTokens)
            {
                t.UsedAt = now;
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập với mật khẩu mới.";
            return RedirectToAction("Login");
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError("", "Yêu cầu đặt lại mật khẩu gặp xung đột tranh chấp. Vui lòng thử lại.");
            return View(input);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError("", "Hệ thống đang bận. Vui lòng thử lại trong giây lát.");
            return View(input);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            logger.LogError("Lỗi xảy ra trong quá trình đặt lại mật khẩu người dùng: {ErrorType}.", ex.GetType().Name);
            ModelState.AddModelError("", "Đã xảy ra lỗi khi đặt lại mật khẩu. Vui lòng thử lại.");
            return View(input);
        }
    }
}
