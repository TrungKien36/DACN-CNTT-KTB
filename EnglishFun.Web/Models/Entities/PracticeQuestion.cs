namespace EnglishFun.Web.Models;

public class PracticeQuestion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid PracticeSetId { get; set; }

    public PracticeSet PracticeSet { get; set; } = null!;

    public int Order { get; set; }

    public string Prompt { get; set; } = "";

    public string QuestionType { get; set; } = "mcq";

    public string OptionsJson { get; set; } = "[]";

    public string CorrectAnswer { get; set; } = "";

    public string Explanation { get; set; } = "";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
