using System.Security.Claims;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class ProfileController(
    AppDbContext db,
    CurrentUser current,
    ILogger<ProfileController> logger
) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == current.Id);
        if (user == null)
        {
            return NotFound();
        }

        var model = await BuildProfileViewModelAsync(user);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Certificate()
    {
        var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == current.Id);
        if (user == null)
        {
            return NotFound();
        }

        var model = await BuildProfileViewModelAsync(user);
        return View(model);
    }

    private async Task<ProfileViewModel> BuildProfileViewModelAsync(AppUser user)
    {
        var today = DateTime.UtcNow.Date;
        var dailyXp = await db.XpEvents
            .AsNoTracking()
            .Where(e => e.UserId == user.Id && e.CreatedAt >= today)
            .SumAsync(e => (int?)e.Amount) ?? 0;

        var completedLessons = await db.Progress.AsNoTracking().CountAsync(p => p.UserId == user.Id);
        var totalLessons = await db.Lessons.AsNoTracking().CountAsync();
        var savedWords = await db.UserVocabularies.AsNoTracking().CountAsync(uv => uv.UserId == user.Id);
        var coachCount = await db.CoachJobs.AsNoTracking().CountAsync(j => j.UserId == user.Id && j.Status == "Succeeded");
        var grammarAttempts = await db.GrammarAttempts.AsNoTracking().CountAsync(g => g.UserId == user.Id);
        var practiceAttempts = await db.PracticeExamAttempts.AsNoTracking().CountAsync(a => a.UserId == user.Id && a.CompletedAt != null);

        var baseScore = user.Cefr switch
        {
            "A1" => 40,
            "A2" => 52,
            "B1" => 65,
            "B2" => 78,
            "C1" => 88,
            "C2" => 95,
            _ => 55
        };

        var skills = new Dictionary<string, int>
        {
            ["Grammar"] = Math.Clamp(baseScore + grammarAttempts * 5 + completedLessons * 2, 25, 100),
            ["Vocabulary"] = Math.Clamp(baseScore + savedWords * 3, 25, 100),
            ["Reading"] = Math.Clamp(baseScore + practiceAttempts * 6 + completedLessons * 3, 25, 100),
            ["Writing"] = Math.Clamp(baseScore + coachCount * 5, 25, 100),
            ["Speaking"] = Math.Clamp(baseScore + coachCount * 4 + completedLessons * 2, 25, 100)
        };

        var start14 = today.AddDays(-13);
        var xpDates = await db.XpEvents.AsNoTracking()
            .Where(e => e.UserId == user.Id && e.CreatedAt >= start14)
            .Select(e => e.CreatedAt)
            .ToListAsync();
        var reviewDates = await db.ReviewLogs.AsNoTracking()
            .Where(r => r.UserId == user.Id && r.ReviewedAt >= start14)
            .Select(r => r.ReviewedAt)
            .ToListAsync();
        var coachDates = await db.CoachJobs.AsNoTracking()
            .Where(j => j.UserId == user.Id && j.CreatedAtUtc >= start14)
            .Select(j => j.CreatedAtUtc)
            .ToListAsync();

        var allDates = xpDates.Concat(reviewDates).Concat(coachDates).Select(d => d.Date).ToList();
        var heatmap = new List<(string DateLabel, int Count)>();
        for (var i = 13; i >= 0; i--)
        {
            var d = today.AddDays(-i);
            var cnt = allDates.Count(x => x == d);
            heatmap.Add((d.ToString("dd/MM"), cnt));
        }

        return new ProfileViewModel
        {
            UserId = user.Id,
            Name = user.Name,
            Email = user.Email,
            Cefr = user.Cefr,
            Role = user.Role,
            Xp = user.Xp,
            Hearts = user.Hearts,
            Streak = user.Streak,
            DailyXpEarned = dailyXp,
            DailyXpGoal = 60,
            CompletedLessonsCount = completedLessons,
            TotalLessonsCount = Math.Max(1, totalLessons),
            SavedWordsCount = savedWords,
            CoachEvaluationsCount = coachCount,
            SkillScores = skills,
            ActivityHeatmap = heatmap,
            UpdateName = new UpdateNameInputModel { Name = user.Name }
        };
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateName([Bind(Prefix = "UpdateName")] UpdateNameInputModel input)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == current.Id);
        if (user == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            var model = new ProfileViewModel
            {
                UserId = user.Id,
                Name = user.Name,
                Email = user.Email,
                Cefr = user.Cefr,
                Role = user.Role,
                Xp = user.Xp,
                Hearts = user.Hearts,
                Streak = user.Streak,
                UpdateName = input
            };
            return View(nameof(Index), model);
        }

        var trimmedName = input.Name.Trim();
        user.Name = trimmedName;
        user.Version = Guid.NewGuid();
        await db.SaveChangesAsync();

        // Refresh authentication cookie with updated Name claim while retaining current SecurityStamp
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
        var stamp = sec.SecurityStamp;

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role),
            new("SecurityStamp", stamp)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        TempData["Success"] = "Cập nhật họ tên thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "ChangePassword")] ChangePasswordInputModel input)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == current.Id);
        if (user == null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            var model = new ProfileViewModel
            {
                UserId = user.Id,
                Name = user.Name,
                Email = user.Email,
                Cefr = user.Cefr,
                Role = user.Role,
                Xp = user.Xp,
                Hearts = user.Hearts,
                Streak = user.Streak,
                UpdateName = new UpdateNameInputModel { Name = user.Name },
                ChangePassword = input
            };
            return View(nameof(Index), model);
        }

        var hasher = new PasswordHasher<AppUser>();
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, input.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("ChangePassword.CurrentPassword", "Mật khẩu hiện tại không chính xác.");
            var model = new ProfileViewModel
            {
                UserId = user.Id,
                Name = user.Name,
                Email = user.Email,
                Cefr = user.Cefr,
                Role = user.Role,
                Xp = user.Xp,
                Hearts = user.Hearts,
                Streak = user.Streak,
                UpdateName = new UpdateNameInputModel { Name = user.Name },
                ChangePassword = input
            };
            return View(nameof(Index), model);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        try
        {
            // Update password hash atomically with security stamp rotation and revocation of outstanding reset tokens
            user.PasswordHash = hasher.HashPassword(user, input.NewPassword);
            user.Version = Guid.NewGuid();

            var now = DateTime.UtcNow;
            var sec = await db.AccountSecurities.SingleOrDefaultAsync(s => s.UserId == user.Id);
            if (sec == null)
            {
                sec = new AccountSecurity { UserId = user.Id };
                db.AccountSecurities.Add(sec);
            }
            sec.SecurityStamp = Guid.NewGuid().ToString("N");
            sec.UpdatedAt = now;

            // Atomically revoke all outstanding password reset links for this user
            var outstandingTokens = await db.PasswordResetTokens
                .Where(t => t.UserId == user.Id && t.UsedAt == null)
                .ToListAsync();
            foreach (var t in outstandingTokens)
            {
                t.UsedAt = now;
            }

            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError("ChangePassword.NewPassword", "Yêu cầu đổi mật khẩu gặp xung đột tranh chấp. Vui lòng thử lại.");
            ModelState.AddModelError(string.Empty, "Yêu cầu đổi mật khẩu gặp xung đột tranh chấp. Vui lòng thử lại.");
            var model = new ProfileViewModel
            {
                UserId = user.Id,
                Name = user.Name,
                Email = user.Email,
                Cefr = user.Cefr,
                Role = user.Role,
                Xp = user.Xp,
                Hearts = user.Hearts,
                Streak = user.Streak,
                UpdateName = new UpdateNameInputModel { Name = user.Name },
                ChangePassword = input
            };
            return View(nameof(Index), model);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 5 or 6)
        {
            await tx.RollbackAsync();
            ModelState.AddModelError("ChangePassword.NewPassword", "Hệ thống đang bận. Vui lòng thử lại trong giây lát.");
            ModelState.AddModelError(string.Empty, "Hệ thống đang bận. Vui lòng thử lại trong giây lát.");
            var model = new ProfileViewModel
            {
                UserId = user.Id,
                Name = user.Name,
                Email = user.Email,
                Cefr = user.Cefr,
                Role = user.Role,
                Xp = user.Xp,
                Hearts = user.Hearts,
                Streak = user.Streak,
                UpdateName = new UpdateNameInputModel { Name = user.Name },
                ChangePassword = input
            };
            return View(nameof(Index), model);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            logger.LogError("Lỗi xảy ra trong quá trình đổi mật khẩu người dùng: {ErrorType}.", ex.GetType().Name);
            ModelState.AddModelError("ChangePassword.NewPassword", "Đã xảy ra lỗi khi cập nhật mật khẩu. Vui lòng thử lại.");
            ModelState.AddModelError(string.Empty, "Đã xảy ra lỗi khi cập nhật mật khẩu. Vui lòng thử lại.");
            var model = new ProfileViewModel
            {
                UserId = user.Id,
                Name = user.Name,
                Email = user.Email,
                Cefr = user.Cefr,
                Role = user.Role,
                Xp = user.Xp,
                Hearts = user.Hearts,
                Streak = user.Streak,
                UpdateName = new UpdateNameInputModel { Name = user.Name },
                ChangePassword = input
            };
            return View(nameof(Index), model);
        }

        // Sign out current session to require fresh login with new password
        await HttpContext.SignOutAsync();

        TempData["Success"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại với mật khẩu mới.";
        return RedirectToAction("Login", "Account");
    }
}
