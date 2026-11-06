using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
namespace EnglishFun.Tests;

public class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 11, 6, 10, 0, 0, TimeSpan.Zero);
    public override DateTimeOffset GetUtcNow() => Now;
}
public class LearningTests : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private AppDbContext db = null!;
    private readonly TestClock clock = new();
    private LearningService service = null!;
    private Guid userId;
    public async Task InitializeAsync()
    {
        await connection.OpenAsync(); db = new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options); await db.Database.EnsureCreatedAsync(); await SeedData.InitializeAsync(db, true, new ConfigurationBuilder().Build());
        userId = (await db.Users.SingleAsync(u => u.Email == "student@demo.local")).Id; service = new(db, clock);
    }
    public async Task DisposeAsync() { await db.DisposeAsync(); await connection.DisposeAsync(); }
    [Theory]
    [InlineData(3, true, 4)]
    [InlineData(3, false, 2)]
    [InlineData(6, true, 6)]
    [InlineData(1, false, 1)]
    public void AdaptiveDifficultyClamps(int level, bool correct, int expected) => Assert.Equal(expected, LearningRules.NextLevel(level, correct));
    [Fact] public void PlacementNeedsExactly12Answers() => Assert.Throws<InvalidOperationException>(() => LearningRules.PlacementLevel([]));
    [Fact]
    public void MatchingRejectsWrongMapAndString()
    {
        var q = new Question { Type = "matching", Answer = "{\"learn\":\"học\",\"practice\":\"luyện tập\"}" };
        Assert.True(LearningRules.Correct(q, "{\"practice\":\"luyện tập\",\"learn\":\"học\"}")); Assert.False(LearningRules.Correct(q, "learn")); Assert.False(LearningRules.Correct(q, "{\"learn\":\"wrong\"}"));
    }
    [Fact]
    public void HeartsAndStreakUseBoundaries()
    {
        var now = clock.Now.UtcDateTime; var user = new AppUser { Hearts = 2, HeartUpdatedAt = now.AddMinutes(-45), Streak = 4, LastStudyDay = now.Date.AddDays(-1) };
        LearningRules.Refill(user, now); Assert.Equal(3, user.Hearts); Assert.Equal(now.AddMinutes(-15), user.HeartUpdatedAt); LearningRules.Study(user, now); LearningRules.Study(user, now); Assert.Equal(5, user.Streak);
    }
    [Fact]
    public async Task FullPlacementHas12DistinctQuestionsAndRejectsReplayAndForeignOwner()
    {
        var session = await service.StartPlacementAsync(userId); var first = session.QuestionId!.Value;
        await Assert.ThrowsAsync<RuleException>(() => service.AnswerPlacementAsync(Guid.NewGuid(), session.Id, first, "anything"));
        for (var i = 0; i < 12; i++)
        {
            var q = await db.Questions.FindAsync(session.QuestionId); Assert.NotNull(q); await service.AnswerPlacementAsync(userId, session.Id, q.Id, q.Answer);
            if (i == 0) await Assert.ThrowsAsync<RuleException>(() => service.AnswerPlacementAsync(userId, session.Id, first, q.Answer));
        }
        Assert.Equal(12, session.Answers.Count); Assert.Equal(12, session.Answers.Select(a => a.QuestionId).Distinct().Count()); Assert.NotNull(session.ResultLevel); Assert.NotNull(session.CompletedAt);
        Assert.Equal(LearningRules.Levels[session.ResultLevel!.Value - 1], (await service.UserAsync(userId)).Cefr);
    }
    private async Task<Guid> FirstLesson() => await db.Lessons.Where(l => l.Course.Track == "general" && l.Order == 1).Select(l => l.Id).SingleAsync();
    private async Task CompleteAsync(LearningRun run)
    {
        while (run.CompletedAt == null) { var questions = await db.Questions.Where(q => q.LessonId == run.LessonId).ToListAsync(); var question = questions.OrderBy(q => q.Prompt).ThenBy(q => q.Id).ElementAt(run.Index); await service.AnswerAsync(userId, run.Id, new() { QuestionId = question.Id, AttemptToken = run.AttemptToken, Answer = question.Answer }); }
    }
    [Fact]
    public async Task LessonRequiresCorrectAnswersAndReplayDoesNotConsumeExtraHeart()
    {
        var lesson = await FirstLesson(); var run = await service.StartLessonAsync(userId, lesson, false); var q = (await db.Questions.Where(q => q.LessonId == lesson).ToListAsync()).OrderBy(q => q.Prompt).ThenBy(q => q.Id).First();
        var wrong = new AnswerInput { QuestionId = q.Id, AttemptToken = run.AttemptToken, Answer = "wrong" }; await service.AnswerAsync(userId, run.Id, wrong); await service.AnswerAsync(userId, run.Id, wrong);
        Assert.Equal(4, (await service.UserAsync(userId)).Hearts); Assert.Equal(0, run.Index); Assert.Empty(await db.Progress.ToListAsync());
        await CompleteAsync(run); Assert.Equal(30, run.XpAwarded); Assert.Equal(30, (await service.UserAsync(userId)).Xp);
        var repeat = await service.StartLessonAsync(userId, lesson, false); await CompleteAsync(repeat); Assert.Equal(0, repeat.XpAwarded); Assert.Equal(30, (await service.UserAsync(userId)).Xp);
    }
    [Fact]
    public async Task ReviewRequiresCompletedLessonAndFreshAnswersThenAwardsOneHeartWithoutXp()
    {
        var lesson = await FirstLesson(); await Assert.ThrowsAsync<RuleException>(() => service.StartLessonAsync(userId, lesson, true)); var run = await service.StartLessonAsync(userId, lesson, false); await CompleteAsync(run);
        var user = await service.UserAsync(userId); user.Hearts = 2; user.HeartUpdatedAt = clock.Now.UtcDateTime; await db.SaveChangesAsync();
        var review = await service.StartLessonAsync(userId, lesson, true); Assert.Null(review.CompletedAt); Assert.Equal(2, user.Hearts); await CompleteAsync(review); Assert.Equal(1, review.HeartsRestored); Assert.Equal(0, review.XpAwarded); Assert.Equal(3, user.Hearts); Assert.Equal(30, user.Xp);
        var again = await service.StartLessonAsync(userId, lesson, true); var questions = (await db.Questions.Where(q => q.LessonId == lesson).ToListAsync()).OrderBy(q => q.Prompt).ThenBy(q => q.Id).ToList();
        for (var i = 0; i < questions.Count - 1; i++) await service.AnswerAsync(userId, again.Id, new() { QuestionId = questions[i].Id, AttemptToken = again.AttemptToken, Answer = questions[i].Answer });
        await Assert.ThrowsAsync<RuleException>(() => service.AnswerAsync(userId, again.Id, new() { QuestionId = questions[^1].Id, AttemptToken = again.AttemptToken, Answer = questions[^1].Answer }));
    }
    [Fact]
    public async Task LockedLessonAndForeignRunsCannotBeUsed()
    {
        var locked = await db.Lessons.Where(l => l.Course.Track == "general" && l.Order == 2).SingleAsync(); await Assert.ThrowsAsync<RuleException>(() => service.StartLessonAsync(userId, locked.Id, false));
        var run = await service.StartLessonAsync(userId, await FirstLesson(), false); await Assert.ThrowsAsync<RuleException>(() => service.AnswerAsync(Guid.NewGuid(), run.Id, new() { Answer = "x" }));
    }
}
