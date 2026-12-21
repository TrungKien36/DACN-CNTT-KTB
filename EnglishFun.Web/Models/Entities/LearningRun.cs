namespace EnglishFun.Web.Models;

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
