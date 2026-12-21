namespace EnglishFun.Web.Models;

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
