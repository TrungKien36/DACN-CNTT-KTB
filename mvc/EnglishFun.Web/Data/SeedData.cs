using System.Text.Json;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext db, bool demo, IConfiguration config)
    {
        if (!await db.Courses.AnyAsync())
        {
            foreach (var (track, title, cefr) in new[] { ("general", "Tiếng Anh mỗi ngày", "A1"), ("toeic", "TOEIC cho công việc", "B1"), ("ielts", "IELTS & tư duy học thuật", "B2") })
            {
                var course = new Course { Title = title, Track = track, Cefr = cefr, Description = "Các bài học ngắn giúp bạn thực hành, ghi nhớ và tiến bộ từng ngày." };
                for (var i = 1; i <= 3; i++)
                {
                    var lesson = new Lesson { Title = new[] { "Chào hỏi và làm quen", "Học tập và công việc", "Kể câu chuyện của bạn" }[i - 1], Order = i };
                    lesson.Questions.AddRange([
                     new(){Type="mcq",Prompt="Chọn câu đúng về ngữ pháp.",OptionsJson=JsonSerializer.Serialize(new[]{"She works in Hanoi.","She work in Hanoi.","She working in Hanoi."}),Answer="She works in Hanoi.",Explanation="Chủ ngữ She đi với động từ works ở hiện tại đơn."},
      new(){Type="matching",Prompt="Ghép từ tiếng Anh với nghĩa tương ứng.",PairsJson="{\"learn\":\"học\",\"journey\":\"hành trình\",\"practice\":\"luyện tập\"}",Answer="{\"learn\":\"học\",\"journey\":\"hành trình\",\"practice\":\"luyện tập\"}",Explanation="learn: học · journey: hành trình · practice: luyện tập."},
      new(){Type="order",Prompt="Sắp xếp các từ thành câu hoàn chỉnh.",OptionsJson=JsonSerializer.Serialize(new[]{"English","every","I","day","study"}),Answer="I study English every day",Explanation="I study English every day: Tôi học tiếng Anh mỗi ngày."},
      new(){Type="listening",Prompt="Nghe và điền từ còn thiếu: I enjoy ___ English.",AudioText="I enjoy learning English.",Answer="learning",Explanation="Sau enjoy, dùng động từ thêm -ing."},
      new(){Type="fill",Prompt="She ___ to school every morning.",Answer="goes",Explanation="Ở hiện tại đơn, chủ ngữ She đi với goes."}
                    ]); course.Lessons.Add(lesson);
                }
                db.Courses.Add(course);
            }
            string[][] bank = [
             ["She ___ a teacher.|is|are|am|be","I have ___ apple.|an|a|some|any","They ___ football every day.|play|plays|playing|played","We ___ students.|are|is|am|be"],
    ["We ___ to Da Nang last summer.|went|go|gone|going","There is not ___ milk left.|much|many|few|several","This book is ___ than that one.|cheaper|cheap|cheapest|more cheap","He has lived here ___ five years.|for|since|during|by"],
    ["If it rains, we ___ at home.|will stay|would stay|stayed|have stayed","I have lived here ___ 2020.|since|for|during|by","The report ___ yesterday.|was reviewed|is reviewing|has reviewing|reviewed","Would you mind ___ the window?|opening|open|opened|to open"],
    ["If I had more time, I ___ a new language.|would learn|will learn|learn|had learned","Despite ___ tired, she finished.|being|be|was|been","By next June, I ___ the course.|will have completed|completed|complete|was completing","The proposal, ___ was submitted late, passed.|which|what|who|whose"],
    ["Not only ___ the deadline, but she exceeded expectations.|did she meet|she met|she did meet|had she meet","The proposal is viable, ___ its cost.|notwithstanding|although|whereas|because","Were the policy to change, demand ___ sharply.|would rise|will rise|rises|has risen","It is imperative that he ___ informed.|be|is|was|has"],
    ["Scarcely ___ the meeting begun when the alarm sounded.|had|did|has|was","His argument rests on a distinction that is, at best, ___.|tenuous|ubiquitous|unequivocal|immutable","The evidence does not ___ such a conclusion.|warrant|defer|exacerbate|preclude","The finding calls into ___ the prevailing theory.|question|answer|thought|opinion"]
            ];
            for (var level = 1; level <= 6; level++) for (var i = 0; i < 12; i++)
            {
                var item = bank[level - 1][i % 4].Split('|'); var choices = item.Skip(1).ToArray(); var rotate = i % 4;
                db.Questions.Add(new() { Placement = true, Level = level, Type = "mcq", Prompt = item[0] + $" (Tình huống {i + 1})", OptionsJson = JsonSerializer.Serialize(choices.Skip(rotate).Concat(choices.Take(rotate))), Answer = item[1], Explanation = "Đáp án đúng: " + item[1] });
            }
        }
        if (demo)
        {
            foreach (var (email, role, name) in new[] { ("student@demo.local", "Student", "Nguyễn Minh Anh"), ("admin@demo.local", "Admin", "Quản trị demo") })
            {
                if (!await db.Users.AnyAsync(u => u.Email == email))
                {
                    var user = new AppUser { Name = name, Email = email, Role = role, Cefr = "B1" }; user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, Guid.NewGuid().ToString() + Guid.NewGuid()); db.Users.Add(user);
                }
            }
        }
        var adminEmail = config["Admin:Email"]; var adminPassword = config["Admin:Password"];
        if (!demo && !string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrEmpty(adminPassword))
        {
            if (adminPassword.Length < 12) throw new InvalidOperationException("Mật khẩu quản trị cần ít nhất 12 ký tự.");
            var email = adminEmail.Trim().ToLowerInvariant(); if (!await db.Users.AnyAsync(u => u.Email == email))
            {
                var user = new AppUser { Name = "Quản trị viên", Email = email, Role = "Admin", Cefr = "C2" }; user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, adminPassword); db.Users.Add(user);
            }
        }
        await db.SaveChangesAsync();
    }
}
