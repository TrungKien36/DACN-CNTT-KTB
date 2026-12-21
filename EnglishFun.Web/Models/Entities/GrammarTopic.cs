using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class GrammarTopic
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(150)]
    public string Title { get; set; } = "";

    [Required, MaxLength(2)]
    public string Cefr { get; set; } = "A1";

    [Required, MaxLength(300)]
    public string Summary { get; set; } = "";

    [Required]
    public string Explanation { get; set; } = "";

    [Required]
    public string Examples { get; set; } = "";

    [Range(1, 1000)]
    public int Order { get; set; }

    public bool IsArchived { get; set; }

    public List<GrammarQuestion> Questions { get; set; } = [];

    public List<GrammarAttempt> Attempts { get; set; } = [];
}
