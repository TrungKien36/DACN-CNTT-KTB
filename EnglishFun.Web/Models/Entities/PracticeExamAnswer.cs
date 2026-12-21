namespace EnglishFun.Web.Models;

public class PracticeExamAnswer
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid AttemptId { get; set; }

    public PracticeExamAttempt Attempt { get; set; } = null!;

    public Guid QuestionId { get; set; }

    public string? SelectedAnswer { get; set; }

    public DateTime AnsweredAt { get; set; } = DateTime.UtcNow;
}
