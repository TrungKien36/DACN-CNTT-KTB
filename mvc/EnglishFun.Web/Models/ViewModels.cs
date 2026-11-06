using System.ComponentModel.DataAnnotations;
namespace EnglishFun.Web.Models;

public class LoginInput
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}
public class RegisterInput
{
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, EmailAddress, MaxLength(254)] public string Email { get; set; } = "";
    [Required, MinLength(10), MaxLength(128), DataType(DataType.Password)] public string Password { get; set; } = "";
    [Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}
public class AnswerInput
{
    public Guid QuestionId { get; set; }
    public Guid AttemptToken { get; set; }
    [Required, MaxLength(4000)] public string Answer { get; set; } = "";
}
public record DashboardModel(AppUser User, List<Course> Courses, HashSet<Guid> Completed, Guid SelectedCourse);
public record LessonPageModel(LearningRun Run, Question? Question, int Total, AppUser User);
public record PlacementPageModel(PlacementSession Session, Question? Question);
public record RankingRow(int Rank, string Name, int Xp, bool IsMe);
public class CoachInput
{
    [Required, MinLength(10), MaxLength(10000)] public string Text { get; set; } = "";
    [RegularExpression("general|ielts|toeic")] public string Exam { get; set; } = "general";
    public string Kind { get; set; } = "writing";
}
public record Correction(string Original, string Suggestion, string Reason);
public record CoachResult(string Mode, string Cefr, double? EstimatedBand, Dictionary<string, double?> Scores, List<Correction> Feedback, string Rewrite, string Disclaimer, string? Transcript = null);
public record CoachPageModel(CoachInput Input, CoachResult? Result = null);
public record AdminModel(List<Course> Courses, List<Question> Questions, int Users, int Completions);
