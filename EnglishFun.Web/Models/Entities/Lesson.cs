using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class Lesson
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid CourseId { get; set; }

    public Course Course { get; set; } = null!;

    [Required, MaxLength(150)]
    public string Title { get; set; } = "";

    [Range(1, 1000)]
    public int Order { get; set; }

    public List<Question> Questions { get; set; } = [];
}
