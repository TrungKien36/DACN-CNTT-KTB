using System.Security.Claims;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public class CurrentUser(AppDbContext db, IHttpContextAccessor accessor)
{
    public Guid Id => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id
        : Guid.Empty;

    public Task<AppUser?> GetAsync() => db.Users.SingleOrDefaultAsync(u => u.Id == Id);

    public async Task<int> GetWalletCoinsAsync()
    {
        if (Id == Guid.Empty) return 0;
        var wallet = await db.UserWallets.AsNoTracking().SingleOrDefaultAsync(w => w.UserId == Id);
        return wallet?.Coins ?? 50;
    }
}
