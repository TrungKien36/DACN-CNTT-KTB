namespace EnglishFun.Web.Models;

public class PracticeSet
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    public string Cefr { get; set; } = "A1";

    public int DurationMinutes { get; set; } = 15;

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public List<PracticeQuestion> Questions { get; set; } = [];

    public List<PracticeExamAttempt> Attempts { get; set; } = [];
}
