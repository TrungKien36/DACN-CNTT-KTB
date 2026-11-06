using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<UserProgress> Progress => Set<UserProgress>();
    public DbSet<LearningRun> LearningRuns => Set<LearningRun>();
    public DbSet<LessonAttempt> LessonAttempts => Set<LessonAttempt>();
    public DbSet<PlacementSession> Placements => Set<PlacementSession>();
    public DbSet<PlacementAnswer> PlacementAnswers => Set<PlacementAnswer>();
    public DbSet<XpEvent> XpEvents => Set<XpEvent>();
    public DbSet<AiEvaluationLog> AiLogs => Set<AiEvaluationLog>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        b.Entity<UserProgress>().HasKey(p => new { p.UserId, p.LessonId });
        b.Entity<Lesson>().HasIndex(l => new { l.CourseId, l.Order }).IsUnique();
        b.Entity<PlacementAnswer>().HasIndex(a => new { a.SessionId, a.Index }).IsUnique();
        foreach (var relationship in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys())) relationship.DeleteBehavior = DeleteBehavior.Restrict;
    }
    public override Task<int> SaveChangesAsync(CancellationToken token = default)
    {
        foreach (var entry in ChangeTracker.Entries<AppUser>().Where(e => e.State == EntityState.Modified)) entry.Entity.Version = Guid.NewGuid();
        return base.SaveChangesAsync(token);
    }
}
