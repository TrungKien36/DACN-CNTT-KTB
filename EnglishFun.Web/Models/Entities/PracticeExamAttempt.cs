namespace EnglishFun.Web.Models;

public class PracticeExamAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public Guid PracticeSetId { get; set; }

    public PracticeSet PracticeSet { get; set; } = null!;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime DeadlineUtc { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string Status { get; set; } = "InProgress";

    public int Score { get; set; }

    public int TotalQuestions { get; set; }

    public string SnapshotJson { get; set; } = "[]";

    public Guid Version { get; set; } = Guid.NewGuid();

    public List<PracticeExamAnswer> Answers { get; set; } = [];
}
