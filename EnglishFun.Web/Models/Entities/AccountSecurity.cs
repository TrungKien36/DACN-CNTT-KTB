namespace EnglishFun.Web.Models;

public class AccountSecurity
{
    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
