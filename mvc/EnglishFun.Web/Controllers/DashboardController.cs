using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Controllers;

[Authorize]
public class DashboardController(AppDbContext db, CurrentUser current, TimeProvider clock) : Controller
{
    public async Task<IActionResult> Index(Guid? course)
    {
        var user = await current.GetAsync(); if (user == null) return RedirectToAction("Login", "Account");
        LearningRules.Refill(user, clock.GetUtcNow().UtcDateTime); await db.SaveChangesAsync();
        var courses = await db.Courses.Include(c => c.Lessons.OrderBy(l => l.Order)).OrderBy(c => c.Track).ToListAsync();
        var selected = courses.FirstOrDefault(c => c.Id == course) ?? courses.FirstOrDefault(c => c.Track == "general") ?? courses.FirstOrDefault();
        var complete = (await db.Progress.Where(p => p.UserId == current.Id).Select(p => p.LessonId).ToListAsync()).ToHashSet();
        return View(new DashboardModel(user, courses, complete, selected?.Id ?? Guid.Empty));
    }
    public async Task<IActionResult> Leaderboard()
    {
        var week = LearningRules.WeekStart(clock.GetUtcNow().UtcDateTime);
        var sums = await db.XpEvents.Where(e => e.CreatedAt >= week).GroupBy(e => e.UserId).Select(g => new { UserId = g.Key, Xp = g.Sum(e => e.Amount) }).OrderByDescending(e => e.Xp).Take(100).ToListAsync();
        var names = await db.Users.Where(u => sums.Select(s => s.UserId).Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Name);
        return View(sums.Select((row, i) => new RankingRow(i + 1, names[row.UserId], row.Xp, row.UserId == current.Id)).ToList());
    }
}
