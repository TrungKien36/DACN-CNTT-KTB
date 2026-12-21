using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class PlacementSession
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public Guid? QuestionId { get; set; }

    [Required, MaxLength(20)]
    public string Mode { get; set; } = "standard"; // "standard" | "advanced"

    public int Level { get; set; } = 3;

    public int Index { get; set; }

    public int? ResultLevel { get; set; }

    public DateTime? QuestionStartedAtUtc { get; set; }

    public DateTime? CompletedAt { get; set; }

    public List<PlacementAnswer> Answers { get; set; } = [];
}
