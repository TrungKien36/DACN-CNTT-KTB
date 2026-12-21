using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class Question
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? LessonId { get; set; }

    public Lesson? Lesson { get; set; }

    [Range(1, 6)]
    public int Level { get; set; } = 3;

    [Required, RegularExpression("mcq|matching|order|fill|listening")]
    public string Type { get; set; } = "mcq";

    [Required, MaxLength(2000)]
    public string Prompt { get; set; } = "";

    public string OptionsJson { get; set; } = "[]";

    public string PairsJson { get; set; } = "{}";

    [Required, MaxLength(4000)]
    public string Answer { get; set; } = "";

    [Required, MaxLength(2000)]
    public string Explanation { get; set; } = "";

    [MaxLength(2000)]
    public string? AudioText { get; set; }

    public bool Placement { get; set; }
}
