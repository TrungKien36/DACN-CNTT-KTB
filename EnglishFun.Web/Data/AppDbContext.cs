using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Data;

/// <summary>
/// Quản lý toàn bộ các bảng cơ sở dữ liệu (Entity Framework Core) của hệ thống EnglishFun.
/// Hỗ trợ cả SQLite (chạy cục bộ) và SQL Server.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // 1. Người dùng & Bảo mật tài khoản
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<AccountSecurity> AccountSecurities => Set<AccountSecurity>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();

    // 2. Khóa học, Bài học, Câu hỏi & Kiểm tra đầu vào thích ứng (CAT12)
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<UserProgress> Progress => Set<UserProgress>();
    public DbSet<LearningRun> LearningRuns => Set<LearningRun>();
    public DbSet<LessonAttempt> LessonAttempts => Set<LessonAttempt>();
    public DbSet<PlacementSession> Placements => Set<PlacementSession>();
    public DbSet<PlacementAnswer> PlacementAnswers => Set<PlacementAnswer>();
    public DbSet<XpEvent> XpEvents => Set<XpEvent>();
    public DbSet<DailyQuestClaim> DailyQuestClaims => Set<DailyQuestClaim>();
    public DbSet<WordSprintScore> WordSprintScores => Set<WordSprintScore>();
    public DbSet<UserWallet> UserWallets => Set<UserWallet>();
    public DbSet<ShopPurchaseLog> ShopPurchaseLogs => Set<ShopPurchaseLog>();

    // 3. Từ vựng, Sổ từ cá nhân & Ôn tập lặp lại cách quãng (SRS)
    public DbSet<VocabularyWord> VocabularyWords => Set<VocabularyWord>();
    public DbSet<UserVocabulary> UserVocabularies => Set<UserVocabulary>();
    public DbSet<ReviewLog> ReviewLogs => Set<ReviewLog>();

    // 4. Chủ điểm Ngữ pháp & Bộ đề luyện thi
    public DbSet<GrammarTopic> GrammarTopics => Set<GrammarTopic>();
    public DbSet<GrammarQuestion> GrammarQuestions => Set<GrammarQuestion>();
    public DbSet<GrammarAttempt> GrammarAttempts => Set<GrammarAttempt>();
    public DbSet<PracticeSet> PracticeSets => Set<PracticeSet>();
    public DbSet<PracticeQuestion> PracticeQuestions => Set<PracticeQuestion>();
    public DbSet<PracticeExamAttempt> PracticeExamAttempts => Set<PracticeExamAttempt>();
    public DbSet<PracticeExamAnswer> PracticeExamAnswers => Set<PracticeExamAnswer>();

    // 5. AI Coach (Ngân hàng đề bài, Hàng đợi chấm bài bất đồng bộ & Hạn mức ngày)
    public DbSet<CoachTopic> CoachTopics => Set<CoachTopic>();
    public DbSet<CoachJob> CoachJobs => Set<CoachJob>();
    public DbSet<CoachQuotaSlot> CoachQuotaSlots => Set<CoachQuotaSlot>();
    public DbSet<AiEvaluationLog> AiLogs => Set<AiEvaluationLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>().HasIndex(u => u.Email).IsUnique();
        b.Entity<UserProgress>().HasKey(p => new { p.UserId, p.LessonId });
        b.Entity<Lesson>().HasIndex(l => new { l.CourseId, l.Order }).IsUnique();
        b.Entity<PlacementAnswer>().HasIndex(a => new { a.SessionId, a.Index }).IsUnique();

        b.Entity<UserVocabulary>().HasKey(uv => new { uv.UserId, uv.WordId });
        b.Entity<VocabularyWord>().HasIndex(w => new { w.Topic, w.Word });
        b.Entity<UserVocabulary>().HasIndex(uv => new { uv.UserId, uv.DueAt });
        b.Entity<ReviewLog>().HasIndex(l => new { l.UserId, l.ReviewedAt });
        b.Entity<GrammarTopic>().HasIndex(t => t.Order);
        b.Entity<GrammarQuestion>().HasIndex(q => new { q.TopicId, q.Order });
        b.Entity<GrammarAttempt>().HasIndex(a => new { a.UserId, a.TopicId, a.Nonce }).IsUnique();

        b.Entity<AccountSecurity>().HasKey(s => s.UserId);
        b.Entity<AccountSecurity>()
            .HasOne(s => s.User)
            .WithOne()
            .HasForeignKey<AccountSecurity>(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<PasswordResetToken>().HasIndex(t => t.TokenHash).IsUnique();
        b.Entity<PasswordResetToken>().HasIndex(t => new { t.UserId, t.ExpiresAt });

        b.Entity<PracticeSet>().HasIndex(s => new { s.Cefr, s.IsArchived });
        b.Entity<PracticeQuestion>().HasIndex(q => new { q.PracticeSetId, q.Order });
        b.Entity<PracticeExamAttempt>().HasIndex(a => new { a.UserId, a.StartedAt });
        b.Entity<PracticeExamAttempt>().Property(a => a.Version).IsConcurrencyToken();
        b.Entity<PracticeExamAnswer>().HasIndex(a => new { a.AttemptId, a.QuestionId }).IsUnique();

        b.Entity<CoachJob>().HasIndex(j => new { j.UserId, j.Nonce }).IsUnique();
        b.Entity<CoachJob>().HasIndex(j => new { j.Status, j.CreatedAtUtc });
        b.Entity<CoachJob>().HasIndex(j => new { j.UserId, j.CreatedAtUtc });
        b.Entity<CoachJob>().Property(j => j.Version).IsConcurrencyToken();

        b.Entity<CoachQuotaSlot>().HasIndex(s => new { s.UserId, s.DateUtc, s.SlotIndex }).IsUnique();
        b.Entity<CoachQuotaSlot>().HasIndex(s => new { s.UserId, s.DateUtc });
        b.Entity<CoachTopic>().HasIndex(t => new { t.Kind, t.Exam, t.Order });
        b.Entity<DailyQuestClaim>().HasIndex(c => new { c.UserId, c.DateUtc, c.QuestKey }).IsUnique();
        b.Entity<DailyQuestClaim>().HasIndex(c => new { c.UserId, c.DateUtc });
        b.Entity<WordSprintScore>().HasIndex(s => new { s.Mode, s.IsFinished, s.Score });
        b.Entity<WordSprintScore>().HasIndex(s => new { s.UserId, s.CompletedAtUtc });
        b.Entity<ShopPurchaseLog>().HasIndex(p => new { p.UserId, p.PurchasedAtUtc });
        b.Entity<ShopPurchaseLog>().HasIndex(p => new { p.UserId, p.ItemKey, p.PurchasedAtUtc });
        b.Entity<UserWallet>().HasKey(w => w.UserId);
        b.Entity<UserWallet>()
            .HasOne(w => w.User)
            .WithOne()
            .HasForeignKey<UserWallet>(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<UserWallet>().Property(w => w.Version).IsConcurrencyToken();

        foreach (var relationship in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            relationship.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken token = default)
    {
        foreach (var entry in ChangeTracker.Entries<AppUser>().Where(e => e.State == EntityState.Modified))
        {
            entry.Entity.Version = Guid.NewGuid();
        }
        foreach (var entry in ChangeTracker.Entries<PracticeExamAttempt>().Where(e => e.State == EntityState.Modified))
        {
            entry.Entity.Version = Guid.NewGuid();
        }
        foreach (var entry in ChangeTracker.Entries<CoachJob>().Where(e => e.State == EntityState.Modified))
        {
            entry.Entity.Version = Guid.NewGuid();
        }
        foreach (var entry in ChangeTracker.Entries<UserWallet>().Where(e => e.State == EntityState.Modified))
        {
            entry.Entity.Version = Guid.NewGuid();
        }
        return base.SaveChangesAsync(token);
    }
}
