namespace EnglishFun.Web.Models;

public class XpEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public int Amount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
