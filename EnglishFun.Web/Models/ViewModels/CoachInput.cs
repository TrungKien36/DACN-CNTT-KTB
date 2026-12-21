using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class CoachInput
{
    [Required, MinLength(10), MaxLength(10000)]
    public string Text { get; set; } = "";

    [RegularExpression("general|ielts|toeic")]
    public string Exam { get; set; } = "general";

    public string Kind { get; set; } = "writing";

    public Guid? TopicId { get; set; }

    public string? TopicTitle { get; set; }

    public string? TopicPrompt { get; set; }

    public string? SuggestedOutlineJson { get; set; }

    [MaxLength(2048)]
    public string? Nonce { get; set; }
}
