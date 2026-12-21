using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class ReviewLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public Guid WordId { get; set; }

    public VocabularyWord Word { get; set; } = null!;

    [Required, MaxLength(20)]
    public string Rating { get; set; } = "";

    public DateTime ReviewedAt { get; set; } = DateTime.UtcNow;

    public DateTime ScheduledDueAt { get; set; }

    public double Interval { get; set; }

    public double Ease { get; set; }

    [Required, MaxLength(64)]
    public string Nonce { get; set; } = "";
}
