using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class UserVocabulary
{
    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public Guid WordId { get; set; }

    public VocabularyWord Word { get; set; } = null!;

    public DateTime DueAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastReviewedAt { get; set; }

    public double Interval { get; set; }

    public double Ease { get; set; } = 2.5;

    public int ReviewCount { get; set; }

    [ConcurrencyCheck]
    public Guid Revision { get; set; } = Guid.NewGuid();
}
