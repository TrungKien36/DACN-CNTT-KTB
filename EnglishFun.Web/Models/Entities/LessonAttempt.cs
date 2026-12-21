namespace EnglishFun.Web.Models;

public class LessonAttempt
{
    public Guid Id { get; set; }

    public Guid RunId { get; set; }

    public LearningRun Run { get; set; } = null!;

    public Guid QuestionId { get; set; }

    public Question Question { get; set; } = null!;

    public bool Correct { get; set; }
}
