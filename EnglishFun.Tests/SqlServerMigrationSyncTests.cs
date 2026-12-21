using EnglishFun.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Tests;

public class SqlServerMigrationSyncTests
{
    [Fact]
    public void SqlServerModelSnapshotMatchesCurrentDbContextWithoutPendingChanges()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=EnglishFun_ModelCheck;Integrated Security=True;TrustServerCertificate=True")
            .Options;

        using var db = new AppDbContext(options);

        Assert.False(db.Database.HasPendingModelChanges(), "EF Core model has changes missing from SQL Server migrations.");
        Assert.Contains("20261209170000_AddCoinsAndGamificationShop", db.Database.GetMigrations());
    }
}
