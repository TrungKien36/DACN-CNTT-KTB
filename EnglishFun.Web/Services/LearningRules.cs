using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using EnglishFun.Web.Models;

namespace EnglishFun.Web.Services;

public static class LearningRules
{
    public static readonly string[] Levels = ["A1", "A2", "B1", "B2", "C1", "C2"];

    private static readonly Regex SituationSuffixRegex = new(
        @"\(\s*(?:tình\s+huống|tinh\s+huong|situation)\s*\d+\s*\)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex BlankRegex = new(
        @"_{2,}",
        RegexOptions.Compiled);

    private static readonly Regex NonWordExceptBlankRegex = new(
        @"[^\p{L}\p{N}_]+",
        RegexOptions.Compiled);

    public static string NormalizePlacementText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        var decoded = WebUtility.HtmlDecode(value);
        decoded = SituationSuffixRegex.Replace(decoded, " ");
        decoded = BlankRegex.Replace(decoded, " ___ ");
        decoded = decoded.ToLowerInvariant();
        decoded = NonWordExceptBlankRegex.Replace(decoded, " ");
        decoded = BlankRegex.Replace(decoded, "___");

        return string.Join(" ", decoded.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    public static string NormalizePlacementOptions(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson))
        {
            return "";
        }

        try
        {
            var raw = JsonSerializer.Deserialize<string[]>(optionsJson) ?? [];
            return string.Join("|", raw
                .Select(NormalizePlacementText)
                .Where(s => s.Length > 0)
                .OrderBy(s => s, StringComparer.Ordinal));
        }
        catch (JsonException)
        {
            return NormalizePlacementText(optionsJson);
        }
    }

    public static string PlacementPromptKey(Question q) =>
        NormalizePlacementText(q.Prompt);

    public static string PlacementContentKey(Question q) =>
        $"{NormalizePlacementText(q.Type)}::{NormalizePlacementText(q.Prompt)}::{NormalizePlacementOptions(q.OptionsJson)}";

    public static bool IsDuplicatePlacementQuestion(Question candidate, IEnumerable<Question> usedQuestions)
    {
        var candidatePromptKey = PlacementPromptKey(candidate);
        var candidateContentKey = PlacementContentKey(candidate);

        foreach (var used in usedQuestions)
        {
            if (used.Id == candidate.Id
                || string.Equals(PlacementPromptKey(used), candidatePromptKey, StringComparison.Ordinal)
                || string.Equals(PlacementContentKey(used), candidateContentKey, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    public const int AdvancedPlacementTimeLimitSeconds = 20;
    public const int AdvancedPlacementServerGraceSeconds = 3;

    public static int NextLevel(int level, bool correct) =>
        Math.Clamp(level + (correct ? 1 : -1), 1, 6);

    public static int NextAdvancedLevel(int level, bool correct) =>
        Math.Clamp(level + (correct ? 1 : -1), 4, 6);

    public static int PlacementLevel(IEnumerable<PlacementAnswer> answers)
    {
        var rows = answers.ToList();
        if (rows.Count != 12)
        {
            throw new InvalidOperationException("Bài kiểm tra cần đủ 12 câu.");
        }

        return Math.Clamp((int)Math.Floor(rows.Average(a => a.Level + (a.Correct ? 0.5 : -0.5)) + 0.5), 1, 6);
    }

    /// <summary>
    /// Chấm điểm nghiêm ngặt cho bài Thử thách vượt cấp nâng cao (B2-C2) chống đoán mò/ăn gian:
    /// - Phải đúng >= 8/12 câu B2-C2 mới được công nhận vượt cấp (B2/C1/C2).
    /// - Nếu đoán mò (~25%, <= 3 câu đúng) sẽ bị xếp ngược về A1; 4-5 câu -> A2; 6-7 câu -> B1.
    /// </summary>
    public static int AdvancedPlacementLevel(IEnumerable<PlacementAnswer> answers)
    {
        var rows = answers.ToList();
        if (rows.Count != 12)
        {
            throw new InvalidOperationException("Bài kiểm tra cần đủ 12 câu.");
        }

        var correctCount = rows.Count(a => a.Correct);
        var c2CorrectCount = rows.Count(a => a.Correct && a.Level >= 6);

        return correctCount switch
        {
            >= 11 when c2CorrectCount >= 4 => 6, // C2
            >= 9 => 5,                           // C1
            >= 8 => 4,                           // B2
            >= 6 => 3,                           // B1 (chưa đủ chuẩn vượt cấp B2)
            >= 4 => 2,                           // A2 (rớt ngược về cơ bản)
            _ => 1                               // A1 (đoán mò / sai nhiều -> chống ăn gian)
        };
    }

    public static (int TierLevel, string Title, string Icon, int CurrentFloorXp, int NextTargetXp) GetRankTier(int xp) =>
        xp switch
        {
            >= 1500 => (5, "Đại sư EnglishFun", "👑", 1500, 1500),
            >= 700 => (4, "Cao thủ Tiếng Anh", "🏅", 700, 1500),
            >= 300 => (3, "Chiến binh Ngôn ngữ", "⚔️", 300, 700),
            >= 100 => (2, "Học giả Tập sự", "📘", 100, 300),
            _ => (1, "Tân binh Khám phá", "🌱", 0, 100)
        };

    public static bool Correct(Question q, string answer)
    {
        try
        {
            if (q.Type == "matching")
            {
                var expected = JsonSerializer.Deserialize<Dictionary<string, string>>(q.Answer);
                var actual = JsonSerializer.Deserialize<Dictionary<string, string>>(answer);

                return expected is not null
                    && actual is not null
                    && expected.Count == actual.Count
                    && expected.All(p => actual.TryGetValue(p.Key, out var value) && value == p.Value);
            }

            if (q.Type == "order" && answer.TrimStart().StartsWith('['))
            {
                answer = string.Join(" ", JsonSerializer.Deserialize<string[]>(answer) ?? []);
            }

            return Normalize(answer) == Normalize(q.Answer);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string Normalize(string value) =>
        string.Join(" ", value.Trim().ToLowerInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static void Refill(AppUser user, DateTime now)
    {
        var gained = Math.Max(0, (int)(now - user.HeartUpdatedAt).TotalMinutes / 30);
        user.Hearts = Math.Min(5, user.Hearts + gained);
        user.HeartUpdatedAt = user.Hearts == 5
            ? now
            : user.HeartUpdatedAt.AddMinutes(gained * 30);
    }

    public static void Study(AppUser user, DateTime now, UserWallet? wallet = null)
    {
        if (user.LastStudyDay?.Date == now.Date)
        {
            return;
        }

        if (user.LastStudyDay?.Date == now.Date.AddDays(-1))
        {
            user.Streak += 1;
        }
        else if (user.LastStudyDay?.Date == now.Date.AddDays(-2) && user.Streak > 0 && wallet != null && wallet.StreakFreezes > 0)
        {
            // Bùa đóng băng Streak bảo vệ chuỗi học khi lỡ nghỉ đúng 1 ngày
            wallet.StreakFreezes -= 1;
            wallet.UpdatedAtUtc = now;
            user.Streak += 1;
        }
        else
        {
            user.Streak = 1;
        }

        user.LastStudyDay = now.Date;
    }

    public static DateTime WeekStart(DateTime now) =>
        now.Date.AddDays(-((int)now.DayOfWeek + 6) % 7);

    public static string Estimate(int level)
    {
        string[] ranges =
        [
            "TOEIC 10–250 · IELTS 1–2",
            "TOEIC 255–400 · IELTS 2.5–3.5",
            "TOEIC 405–600 · IELTS 4–5",
            "TOEIC 605–780 · IELTS 5.5–6.5",
            "TOEIC 785–900 · IELTS 7–8",
            "TOEIC 905–990 · IELTS 8.5–9"
        ];

        return ranges[Math.Clamp(level, 1, 6) - 1];
    }
}
