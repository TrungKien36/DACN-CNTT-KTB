using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class GrammarQuestion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TopicId { get; set; }

    public GrammarTopic Topic { get; set; } = null!;

    [Required, MaxLength(500)]
    public string Prompt { get; set; } = "";

    [Required]
    public string OptionsJson { get; set; } = "[]";

    [Required, MaxLength(200)]
    public string Answer { get; set; } = "";

    [Required, MaxLength(1000)]
    public string Explanation { get; set; } = "";

    [Range(1, 1000)]
    public int Order { get; set; }
}
