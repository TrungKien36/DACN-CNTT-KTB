using System.Security.Claims;
using EnglishFun.Web.Controllers;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
    [Fact]
    public async Task PlacementRejectsBankUnder12Questions()
    {
        var toRemove = await db.Questions.Where(q => q.Placement).Skip(11).ToListAsync();
        db.Questions.RemoveRange(toRemove);
        await db.SaveChangesAsync();
        var ex = await Assert.ThrowsAsync<RuleException>(() => service.StartPlacementAsync(userId));
        Assert.Contains("12", ex.Message);
    }
    [Fact]
    public async Task PlacementReloadKeepsSameQuestionAndResubmitDoesNotDuplicate()
    {
        var session = await service.StartPlacementAsync(userId);
        var initialQuestionId = session.QuestionId!.Value;
        var controller = new PlacementController(db, ForUser(userId), service);
        var run1 = Assert.IsType<ViewResult>(await controller.Run(session.Id));
        var run2 = Assert.IsType<ViewResult>(await controller.Run(session.Id));
        var model1 = Assert.IsType<PlacementPageModel>(run1.Model);
        var model2 = Assert.IsType<PlacementPageModel>(run2.Model);
        Assert.Equal(initialQuestionId, model1.Question!.Id);
        Assert.Equal(initialQuestionId, model2.Question!.Id);

        var q = await db.Questions.SingleAsync(x => x.Id == initialQuestionId);
        await service.AnswerPlacementAsync(userId, session.Id, q.Id, q.Answer);
        await Assert.ThrowsAsync<RuleException>(() => service.AnswerPlacementAsync(userId, session.Id, q.Id, q.Answer));
        Assert.Equal(1, await db.PlacementAnswers.CountAsync(a => a.SessionId == session.Id));
    }
    [Fact]
    public async Task PlacementConcurrentSubmissionsDoNotDuplicateOrCorruptSession()
    {
        var session = await service.StartPlacementAsync(userId);
        var q = await db.Questions.SingleAsync(x => x.Id == session.QuestionId);

        await using var db2 = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        var service2 = new LearningService(db2, clock);

        var results = await Task.WhenAll(
            CaptureAsync(() => service.AnswerPlacementAsync(userId, session.Id, q.Id, q.Answer)),
            CaptureAsync(() => service2.AnswerPlacementAsync(userId, session.Id, q.Id, q.Answer))
        );

        Assert.Equal(1, results.Count(r => r == null));
        Assert.Equal(1, results.Count(r => r is RuleException));
        var updated = await db.Placements.AsNoTracking().Include(p => p.Answers).SingleAsync(p => p.Id == session.Id);
        Assert.Equal(1, updated.Index);
        Assert.Single(updated.Answers);
    }
    [Fact]
    public async Task PlacementCompletesOnlyOnceAndBlocksForeignUserAccess()
    {
        var session = await service.StartPlacementAsync(userId);
        var otherUserId = (await db.Users.SingleAsync(u => u.Email == "admin@demo.local")).Id;
        var foreignController = new PlacementController(db, ForUser(otherUserId), service);
        Assert.IsType<NotFoundResult>(await foreignController.Run(session.Id));
        Assert.IsType<NotFoundResult>(await foreignController.Answer(session.Id, new AnswerInput { QuestionId = session.QuestionId!.Value, Answer = "any" }));
        await Assert.ThrowsAsync<RuleException>(() => service.AnswerPlacementAsync(otherUserId, session.Id, session.QuestionId!.Value, "any"));

        Guid lastQuestionId = Guid.Empty;
        string lastAnswer = "";
        for (var i = 0; i < 12; i++)
        {
            var q = await db.Questions.FindAsync(session.QuestionId);
            Assert.NotNull(q);
            lastQuestionId = q.Id;
            lastAnswer = q.Answer;
            await service.AnswerPlacementAsync(userId, session.Id, q.Id, q.Answer);
        }

        var completedAt = session.CompletedAt;
        var resultLevel = session.ResultLevel;
        Assert.NotNull(completedAt);
        Assert.NotNull(resultLevel);

        await Assert.ThrowsAsync<RuleException>(() => service.AnswerPlacementAsync(userId, session.Id, lastQuestionId, lastAnswer));
        Assert.Equal(12, await db.PlacementAnswers.CountAsync(a => a.SessionId == session.Id));
        Assert.Equal(completedAt, session.CompletedAt);
        Assert.Equal(resultLevel, session.ResultLevel);
    }
    [Fact]
    public void PlacementDetectsThreeVariantsOfIHaveAppleAndSamePromptDifferentOptions()
    {
        var q10 = new Question { Placement = true, Level = 1, Type = "mcq", Prompt = "I have ___ apple. (Tình huống 10)", OptionsJson = "[\"a\",\"some\",\"any\",\"an\"]", Answer = "an" };
        var q2 = new Question { Placement = true, Level = 1, Type = "mcq", Prompt = "I have ___ apple. (Tình huống 2)", OptionsJson = "[\"an\",\"a\",\"some\",\"any\"]", Answer = "an" };
        var q6 = new Question { Placement = true, Level = 1, Type = "mcq", Prompt = "I have ___ apple. (Tình huống 6)", OptionsJson = "[\"some\",\"any\",\"an\",\"a\"]", Answer = "an" };
        var qEntity = new Question { Placement = true, Level = 1, Type = "mcq", Prompt = "  i   HAVE &#95;&#95;&#95; APPLE!!  ", OptionsJson = "[\"other\",\"choices\"]", Answer = "other" };

        Assert.Equal("i have ___ apple", LearningRules.PlacementPromptKey(q10));
        Assert.Equal("i have ___ apple", LearningRules.PlacementPromptKey(q2));
        Assert.Equal("i have ___ apple", LearningRules.PlacementPromptKey(q6));
        Assert.Equal("i have ___ apple", LearningRules.PlacementPromptKey(qEntity));

        Assert.Equal(LearningRules.PlacementContentKey(q10), LearningRules.PlacementContentKey(q2));
        Assert.Equal(LearningRules.PlacementContentKey(q2), LearningRules.PlacementContentKey(q6));

        Assert.True(LearningRules.IsDuplicatePlacementQuestion(q2, [q10]));
        Assert.True(LearningRules.IsDuplicatePlacementQuestion(q6, [q10]));
        Assert.True(LearningRules.IsDuplicatePlacementQuestion(qEntity, [q10]));
    }
    [Fact]
    public async Task PlacementSeedHasNoDuplicatePromptsAndSessionHas12DistinctNormalizedContents()
    {
        var bank = await db.Questions.Where(q => q.Placement).ToListAsync();
        Assert.Equal(72, bank.Count);
        Assert.All(bank, q => Assert.DoesNotContain("(Tình huống", q.Prompt, StringComparison.OrdinalIgnoreCase));
        Assert.Equal(bank.Count, bank.Select(LearningRules.PlacementPromptKey).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(bank.Count, bank.Select(LearningRules.PlacementContentKey).Distinct(StringComparer.Ordinal).Count());

        // Simulate user answering wrong repeatedly to stay at Level 1 (the exact browser failure scenario)
        var session = await service.StartPlacementAsync(userId);
        var seenIds = new HashSet<Guid>();
        var seenPromptKeys = new HashSet<string>(StringComparer.Ordinal);
        var seenContentKeys = new HashSet<string>(StringComparer.Ordinal);

        for (var i = 0; i < 12; i++)
        {
            var q = await db.Questions.SingleAsync(x => x.Id == session.QuestionId);
            Assert.True(seenIds.Add(q.Id));
            Assert.True(seenPromptKeys.Add(LearningRules.PlacementPromptKey(q)));
            Assert.True(seenContentKeys.Add(LearningRules.PlacementContentKey(q)));
            await service.AnswerPlacementAsync(userId, session.Id, q.Id, "__wrong_answer__");
        }

        Assert.Equal(12, seenIds.Count);
        Assert.Equal(12, seenPromptKeys.Count);
        Assert.Equal(12, seenContentKeys.Count);
    }
    [Fact]
    public async Task PlacementRejectsBankWithOnly11DistinctContentsEvenWhenDuplicateRowsExist()
    {
        var allPlacement = await db.Questions.Where(q => q.Placement).ToListAsync();
        var keep11 = allPlacement.Take(11).ToList();
        var toRemove = allPlacement.Skip(11).ToList();
        db.Questions.RemoveRange(toRemove);

        // Add 3 duplicate-content variants ("I have ___ apple. (Tình huống 10/2/6)") and 1 same-prompt-different-options row
        db.Questions.AddRange(
            new Question { Placement = true, Level = 1, Type = "mcq", Prompt = keep11[0].Prompt + " (Tình huống 10)", OptionsJson = keep11[0].OptionsJson, Answer = keep11[0].Answer, Explanation = "dup" },
            new Question { Placement = true, Level = 1, Type = "mcq", Prompt = keep11[0].Prompt + " (Tình huống 2)", OptionsJson = keep11[0].OptionsJson, Answer = keep11[0].Answer, Explanation = "dup" },
            new Question { Placement = true, Level = 1, Type = "mcq", Prompt = keep11[0].Prompt + " (Tình huống 6)", OptionsJson = keep11[0].OptionsJson, Answer = keep11[0].Answer, Explanation = "dup" },
            new Question { Placement = true, Level = 2, Type = "mcq", Prompt = keep11[1].Prompt.ToUpperInvariant(), OptionsJson = "[\"different\",\"options\"]", Answer = "different", Explanation = "dup" }
        );
        await db.SaveChangesAsync();

        // Total placement rows = 15 (>= 12), but distinct normalized content count is only 11!
        Assert.Equal(15, await db.Questions.CountAsync(q => q.Placement));
        var ex = await Assert.ThrowsAsync<RuleException>(() => service.StartPlacementAsync(userId));
        Assert.Contains("12", ex.Message);
    }
    private CurrentUser ForUser(Guid id) => new(db, new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = new(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, id.ToString())])) } });
    private static async Task<Exception?> CaptureAsync(Func<Task> action)
    {
        try { await action(); return null; }
        catch (Exception ex) { return ex; }
    }
}
