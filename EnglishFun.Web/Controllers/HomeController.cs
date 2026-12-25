using System.Diagnostics;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Controllers;

public class HomeController(AppDbContext db, CurrentUser current) : Controller
{
    public async Task<IActionResult> Index()
    {
        var cefr = "A1";
        var completedInFirstTrack = 0;
        var isAuthenticated = false;

        if (User.Identity?.IsAuthenticated == true && current.Id != Guid.Empty)
        {
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == current.Id);
            if (user != null)
            {
                isAuthenticated = true;
                cefr = user.Cefr;

                var targetCourse = await db.Courses.AsNoTracking()
                    .Where(c => c.Cefr == user.Cefr)
                    .OrderBy(c => c.Id)
                    .FirstOrDefaultAsync()
                    ?? await db.Courses.AsNoTracking().OrderBy(c => c.Id).FirstOrDefaultAsync();

                if (targetCourse != null)
                {
                    var courseLessonIds = await db.Lessons.AsNoTracking()
                        .Where(l => l.CourseId == targetCourse.Id)
                        .Select(l => l.Id)
                        .ToListAsync();

                    completedInFirstTrack = await db.Progress.AsNoTracking()
                        .CountAsync(p => p.UserId == user.Id && courseLessonIds.Contains(p.LessonId));
                }
            }
        }

        ViewBag.HeroCefr = cefr;
        ViewBag.HeroCompletedCount = completedInFirstTrack;
        ViewBag.HeroIsAuthenticated = isAuthenticated;

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var model = new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        };

        return View(model);
    }
}
