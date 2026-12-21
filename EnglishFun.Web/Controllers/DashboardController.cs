using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class DashboardController(
    AppDbContext db,
    CurrentUser current,
    TimeProvider clock,
    GamificationService gamification
) : Controller
{
    public async Task<IActionResult> Index(Guid? course)
    {
        var user = await current.GetAsync();
        if (user == null)
        {
            return RedirectToAction("Login", "Account");
        }

        LearningRules.Refill(user, clock.GetUtcNow().UtcDateTime);
        await db.SaveChangesAsync();

        var courses = await db.Courses
            .Include(c => c.Lessons.OrderBy(l => l.Order))
            .ToListAsync();
        courses = courses
            .OrderBy(c =>
            {
                var idx = Array.IndexOf(LearningRules.Levels, c.Cefr);
                return idx < 0 ? 99 : idx;
            })
            .ThenBy(c => c.Track)
            .ToList();

        var selected = courses.FirstOrDefault(c => c.Id == course)
            ?? courses.FirstOrDefault(c => c.Track == "general")
            ?? courses.FirstOrDefault();

        var complete = (await db.Progress
            .Where(p => p.UserId == current.Id)
            .Select(p => p.LessonId)
            .ToListAsync()).ToHashSet();

        var now = clock.GetUtcNow().UtcDateTime;
        var dueCount = await db.UserVocabularies
            .CountAsync(uv => uv.UserId == current.Id && uv.DueAt <= now && !uv.Word.IsArchived);
        var savedWordCount = await db.UserVocabularies
            .CountAsync(uv => uv.UserId == current.Id && !uv.Word.IsArchived);

        var gamificationSummary = await gamification.GetSummaryAsync(user);

        var model = new DashboardModel(user, courses, complete, selected?.Id ?? Guid.Empty, dueCount, savedWordCount, gamificationSummary);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClaimQuest(string questKey)
    {
        var (success, message, _) = await gamification.ClaimDailyQuestAsync(current.Id, questKey);
        if (success)
        {
            TempData["Success"] = message;
        }
        else
        {
            TempData["Error"] = message;
        }

        return RedirectToAction("Index");
    }

    public async Task<IActionResult> Leaderboard()
    {
        var week = LearningRules.WeekStart(clock.GetUtcNow().UtcDateTime);

        var sums = await db.XpEvents
            .Where(e => e.CreatedAt >= week)
            .GroupBy(e => e.UserId)
            .Select(g => new { UserId = g.Key, Xp = g.Sum(e => e.Amount) })
            .OrderByDescending(e => e.Xp)
            .Take(100)
            .ToListAsync();

        var userIds = sums.Select(s => s.UserId).ToList();
        var names = await db.Users
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Name);

        var rows = sums.Select((row, i) => new RankingRow(
            Rank: i + 1,
            Name: names.GetValueOrDefault(row.UserId, "Học viên"),
            Xp: row.Xp,
            IsMe: row.UserId == current.Id
        )).ToList();

        return View(rows);
    }
}
