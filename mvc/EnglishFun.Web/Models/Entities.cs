using System.ComponentModel.DataAnnotations;
namespace EnglishFun.Web.Models;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(254)] public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    [MaxLength(20)] public string Role { get; set; } = "Student";
    [MaxLength(2)] public string Cefr { get; set; } = "A1";
    public int Xp { get; set; }
    public int Hearts { get; set; } = 5;
    public int Streak { get; set; }
    public DateTime HeartUpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastStudyDay { get; set; }
    public DateTime? LastReviewAt { get; set; }
    [ConcurrencyCheck] public Guid Version { get; set; } = Guid.NewGuid();
}
public class Course
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [Required, RegularExpression("general|toeic|ielts")] public string Track { get; set; } = "general";
    [Required, RegularExpression("A1|A2|B1|B2|C1|C2")] public string Cefr { get; set; } = "A1";
    [Required, MaxLength(2000)] public string Description { get; set; } = "";
    public List<Lesson> Lessons { get; set; } = [];
}
public class Lesson
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CourseId { get; set; }
    public Course Course { get; set; } = null!;
    [Required, MaxLength(150)] public string Title { get; set; } = "";
    [Range(1, 1000)] public int Order { get; set; }
    public List<Question> Questions { get; set; } = [];
}
public class Question
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? LessonId { get; set; }
    public Lesson? Lesson { get; set; }
    [Range(1, 6)] public int Level { get; set; } = 3;
    [Required, RegularExpression("mcq|matching|order|fill|listening")] public string Type { get; set; } = "mcq";
    [Required, MaxLength(2000)] public string Prompt { get; set; } = "";
    public string OptionsJson { get; set; } = "[]";
    public string PairsJson { get; set; } = "{}";
    [Required, MaxLength(4000)] public string Answer { get; set; } = "";
    [Required, MaxLength(2000)] public string Explanation { get; set; } = "";
    [MaxLength(2000)] public string? AudioText { get; set; }
    public bool Placement { get; set; }
}
public class UserProgress
{
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public Guid LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}
public class LearningRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public Guid LessonId { get; set; }
    public Lesson Lesson { get; set; } = null!;
    public bool IsReview { get; set; }
    public int Index { get; set; }
    public Guid AttemptToken { get; set; } = Guid.NewGuid();
    public DateTime? CompletedAt { get; set; }
    public int XpAwarded { get; set; }
    public int HeartsRestored { get; set; }
    public string? Feedback { get; set; }
    public bool? LastCorrect { get; set; }
}
public class LessonAttempt
{
    public Guid Id { get; set; }
    public Guid RunId { get; set; }
    public LearningRun Run { get; set; } = null!;
    public Guid QuestionId { get; set; }
    public Question Question { get; set; } = null!;
    public bool Correct { get; set; }
}
public class PlacementSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public Guid? QuestionId { get; set; }
    public int Level { get; set; } = 3;
    public int Index { get; set; }
    public int? ResultLevel { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<PlacementAnswer> Answers { get; set; } = [];
}
public class PlacementAnswer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SessionId { get; set; }
    public PlacementSession Session { get; set; } = null!;
    public Guid QuestionId { get; set; }
    public int Index { get; set; }
    public int Level { get; set; }
    public bool Correct { get; set; }
}
public class XpEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public int Amount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class AiEvaluationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string Kind { get; set; } = "writing";
    public string Mode { get; set; } = "mock";
    public string Cefr { get; set; } = "A2";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
