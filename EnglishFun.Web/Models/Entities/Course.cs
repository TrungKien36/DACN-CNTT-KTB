using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class Course
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(150)]
    public string Title { get; set; } = "";

    [Required, RegularExpression("general|toeic|ielts")]
    public string Track { get; set; } = "general";

    [Required, RegularExpression("A1|A2|B1|B2|C1|C2")]
    public string Cefr { get; set; } = "A1";

    [Required, MaxLength(2000)]
    public string Description { get; set; } = "";

    public List<Lesson> Lessons { get; set; } = [];
}
