using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class GrammarAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public Guid TopicId { get; set; }

    public GrammarTopic Topic { get; set; } = null!;

    [Required, MaxLength(64)]
    public string Nonce { get; set; } = "";

    public int Score { get; set; }

    public int Total { get; set; }

    public int Percentage { get; set; }

    [Required]
    public string AnswersJson { get; set; } = "[]";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
