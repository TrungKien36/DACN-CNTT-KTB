using System.Text.Json;
using EnglishFun.Web.Models;
namespace EnglishFun.Web.Services;

public static class LearningRules
{
    public static readonly string[] Levels = ["A1", "A2", "B1", "B2", "C1", "C2"];
    public static int NextLevel(int level, bool correct) => Math.Clamp(level + (correct ? 1 : -1), 1, 6);
    public static int PlacementLevel(IEnumerable<PlacementAnswer> answers)
    {
        var rows = answers.ToList(); if (rows.Count != 12) throw new InvalidOperationException("Bài kiểm tra cần đủ 12 câu.");
        return Math.Clamp((int)Math.Floor(rows.Average(a => a.Level + (a.Correct ? 0.5 : -0.5)) + 0.5), 1, 6);
    }
    public static bool Correct(Question q, string answer)
    {
        try
        {
            if (q.Type == "matching")
            {
                var expected = JsonSerializer.Deserialize<Dictionary<string, string>>(q.Answer);
                var actual = JsonSerializer.Deserialize<Dictionary<string, string>>(answer);
                return expected is not null && actual is not null && expected.Count == actual.Count && expected.All(p => actual.TryGetValue(p.Key, out var value) && value == p.Value);
            }
            if (q.Type == "order" && answer.TrimStart().StartsWith('[')) answer = string.Join(" ", JsonSerializer.Deserialize<string[]>(answer) ?? []);
            return Normalize(answer) == Normalize(q.Answer);
        }
        catch (JsonException) { return false; }
    }
    private static string Normalize(string value) => string.Join(" ", value.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    public static void Refill(AppUser user, DateTime now)
    {
        var gained = Math.Max(0, (int)(now - user.HeartUpdatedAt).TotalMinutes / 30);
        user.Hearts = Math.Min(5, user.Hearts + gained);
        user.HeartUpdatedAt = user.Hearts == 5 ? now : user.HeartUpdatedAt.AddMinutes(gained * 30);
    }
    public static void Study(AppUser user, DateTime now)
    {
        if (user.LastStudyDay?.Date == now.Date) return;
        user.Streak = user.LastStudyDay?.Date == now.Date.AddDays(-1) ? user.Streak + 1 : 1; user.LastStudyDay = now.Date;
    }
    public static DateTime WeekStart(DateTime now) => now.Date.AddDays(-((int)now.DayOfWeek + 6) % 7);
    public static string Estimate(int level)
    {
        string[] ranges = ["TOEIC 10–250 · IELTS 1–2", "TOEIC 255–400 · IELTS 2.5–3.5", "TOEIC 405–600 · IELTS 4–5", "TOEIC 605–780 · IELTS 5.5–6.5", "TOEIC 785–900 · IELTS 7–8", "TOEIC 905–990 · IELTS 8.5–9"];
        return ranges[Math.Clamp(level, 1, 6) - 1];
    }
}
