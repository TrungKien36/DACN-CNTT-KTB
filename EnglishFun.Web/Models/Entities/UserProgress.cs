namespace EnglishFun.Web.Models;

public class UserProgress
{
    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public Guid LessonId { get; set; }

    public Lesson Lesson { get; set; } = null!;

    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
}
