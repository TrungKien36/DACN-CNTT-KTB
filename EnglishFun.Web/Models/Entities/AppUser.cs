using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(100)]
    public string Name { get; set; } = "";

    [MaxLength(254)]
    public string Email { get; set; } = "";

    public string PasswordHash { get; set; } = "";

    [MaxLength(20)]
    public string Role { get; set; } = "Student";

    [MaxLength(2)]
    public string Cefr { get; set; } = "A1";

    public int Xp { get; set; }

    public int Hearts { get; set; } = 5;

    public int Streak { get; set; }

    public DateTime HeartUpdatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? LastStudyDay { get; set; }

    public DateTime? LastReviewAt { get; set; }

    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
}
