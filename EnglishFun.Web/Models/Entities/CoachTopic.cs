using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class CoachTopic
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(20)]
    public string Kind { get; set; } = "writing"; // "writing" | "speaking"

    [Required, MaxLength(20)]
    public string Exam { get; set; } = "general"; // "general" | "ielts" | "toeic"

    [Required, MaxLength(200)]
    public string Title { get; set; } = "";

    [Required, MaxLength(2000)]
    public string Prompt { get; set; } = "";

    [MaxLength(4000)]
    public string SuggestedOutlineJson { get; set; } = "[]";

    public int TimeLimitMinutes { get; set; } = 20;

    public int MinWords { get; set; } = 120;

    public int MaxWords { get; set; } = 350;

    public int Order { get; set; }

    public bool IsActive { get; set; } = true;
}
