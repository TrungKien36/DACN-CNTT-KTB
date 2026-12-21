using System.Data;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace EnglishFun.Web.Services;

public class LearningService(AppDbContext db, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public async Task<AppUser> UserAsync(Guid id) =>
        await db.Users.SingleOrDefaultAsync(u => u.Id == id)
        ?? throw new RuleException("Tài khoản không còn tồn tại.");

    public async Task<Lesson> AllowedLessonAsync(Guid id, Guid userId)
    {
        var lesson = await db.Lessons
            .Include(l => l.Course)
            .Include(l => l.Questions)
            .SingleOrDefaultAsync(l => l.Id == id)
            ?? throw new RuleException("Không tìm thấy bài học.");

        var user = await UserAsync(userId);
        if (Array.IndexOf(LearningRules.Levels, lesson.Course.Cefr) > Array.IndexOf(LearningRules.Levels, user.Cefr))
        {
            throw new RuleException("Hãy làm bài kiểm tra đầu vào để mở khóa lộ trình này.");
        }

        var earlier = await db.Lessons
            .Where(l => l.CourseId == lesson.CourseId && l.Order < lesson.Order)
            .Select(l => l.Id)
            .ToListAsync();

        var completed = await db.Progress
            .Where(p => p.UserId == userId && earlier.Contains(p.LessonId))
            .CountAsync();

        if (completed != earlier.Count)
        {
            throw new RuleException("Hoàn thành các bài trước để mở khóa bài này.");
        }

        return lesson;
    }

    public async Task<LearningRun> StartLessonAsync(Guid userId, Guid lessonId, bool review)
    {
        var lesson = await AllowedLessonAsync(lessonId, userId);
        if (lesson.Questions.Count == 0)
        {
            throw new RuleException("Bài học đang được chuẩn bị. Hãy chọn bài khác.");
        }

        if (review && !await db.Progress.AnyAsync(p => p.UserId == userId && p.LessonId == lessonId))
        {
            throw new RuleException("Chỉ ôn tập bài đã hoàn thành.");
        }

        var run = new LearningRun
        {
            UserId = userId,
            LessonId = lessonId,
            IsReview = review
        };

        db.LearningRuns.Add(run);
        await db.SaveChangesAsync();
        return run;
    }

    public async Task AnswerAsync(Guid userId, Guid runId, AnswerInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var run = await db.LearningRuns
            .Include(r => r.Lesson)
            .ThenInclude(l => l.Questions)
            .SingleOrDefaultAsync(r => r.Id == runId && r.UserId == userId)
            ?? throw new RuleException("Không tìm thấy lượt học.");

        if (await db.LessonAttempts.AnyAsync(a => a.Id == input.AttemptToken && a.RunId == run.Id))
        {
            return;
        }

        if (run.CompletedAt != null)
        {
            throw new RuleException("Lượt học đã hoàn thành.");
        }

        var questions = run.Lesson.Questions
            .OrderBy(q => q.Prompt)
            .ThenBy(q => q.Id)
            .ToList();

        if (run.Index >= questions.Count
            || questions[run.Index].Id != input.QuestionId
            || run.AttemptToken != input.AttemptToken)
        {
            throw new RuleException("Câu hỏi đã thay đổi. Vui lòng tải lại trang.");
        }

        var user = await UserAsync(userId);
        LearningRules.Refill(user, Now);

        if (user.Hearts == 0 && !run.IsReview)
        {
            throw new RuleException("Bạn đã hết tim. Hãy ôn bài đã hoàn thành hoặc đợi tim hồi sau 30 phút.");
        }

        var question = questions[run.Index];
        var correct = LearningRules.Correct(question, input.Answer);

        db.LessonAttempts.Add(new LessonAttempt
        {
            Id = input.AttemptToken,
            RunId = run.Id,
            QuestionId = question.Id,
            Correct = correct
        });

        run.AttemptToken = Guid.NewGuid();
        run.LastCorrect = correct;
        run.Feedback = question.Explanation;

        if (correct)
        {
            run.Index++;
        }
        else if (!run.IsReview)
        {
            if (user.Hearts == 5)
            {
                user.HeartUpdatedAt = Now;
            }
            user.Hearts--;
        }

        if (run.Index == questions.Count)
        {
            if (run.IsReview)
            {
                if (user.LastReviewAt.HasValue && Now - user.LastReviewAt.Value < TimeSpan.FromMinutes(30))
                {
                    throw new RuleException("Mỗi 30 phút chỉ nhận tim ôn tập một lần.");
                }

                if (user.Hearts < 5)
                {
                    user.Hearts++;
                    run.HeartsRestored = 1;
                    user.LastReviewAt = Now;
                }
            }
            else if (!await db.Progress.AnyAsync(p => p.UserId == userId && p.LessonId == run.LessonId))
            {
                db.Progress.Add(new UserProgress
                {
                    UserId = userId,
                    LessonId = run.LessonId,
                    CompletedAt = Now
                });

                user.Xp += 30;
                run.XpAwarded = 30;
                var wallet = await db.UserWallets.SingleOrDefaultAsync(w => w.UserId == userId);
                if (wallet == null)
                {
                    wallet = new UserWallet { UserId = userId, Coins = 50, UpdatedAtUtc = Now };
                    db.UserWallets.Add(wallet);
                }
                wallet.Coins += 20;
                wallet.UpdatedAtUtc = Now;
                LearningRules.Study(user, Now, wallet);

                db.XpEvents.Add(new XpEvent
                {
                    UserId = userId,
                    Amount = 30,
                    CreatedAt = Now
                });
            }

            run.CompletedAt = Now;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static readonly SemaphoreSlim PlacementLock = new(1, 1);

    public async Task<PlacementSession> StartPlacementAsync(Guid userId, string mode = "standard")
    {
        await PlacementLock.WaitAsync();
        try
        {
            var normalizedMode = string.Equals(mode, "advanced", StringComparison.OrdinalIgnoreCase)
                ? "advanced"
                : "standard";

            var bank = await LoadValidPlacementBankAsync();
            var eligibleBank = normalizedMode == "advanced"
                ? bank.Where(q => q.Level >= 4).ToList()
                : bank;

            var distinctContentCount = eligibleBank
                .Select(LearningRules.PlacementPromptKey)
                .Distinct(StringComparer.Ordinal)
                .Count();

            if (distinctContentCount < 12)
            {
                throw new RuleException(normalizedMode == "advanced"
                    ? "Ngân hàng câu hỏi nâng cao (B2-C2) chưa đủ 12 câu khác nhau."
                    : "Ngân hàng câu hỏi chưa đủ 12 câu có nội dung khác nhau cho bài kiểm tra.");
            }

            var startLevel = normalizedMode == "advanced" ? 5 : 3;
            var question = ChooseQuestionFromBank(eligibleBank, startLevel, []);
            var session = new PlacementSession
            {
                UserId = userId,
                Mode = normalizedMode,
                Level = startLevel,
                QuestionId = question.Id,
                QuestionStartedAtUtc = Now
            };

            db.Placements.Add(session);
            await db.SaveChangesAsync();
            return session;
        }
        finally
        {
            PlacementLock.Release();
        }
    }

    private async Task<List<Question>> LoadValidPlacementBankAsync()
    {
        var raw = await db.Questions
            .Where(q => q.Placement && q.Level >= 1 && q.Level <= 6 && q.Prompt != "" && q.Answer != "")
            .ToListAsync();

        return raw
            .Where(q => !string.IsNullOrWhiteSpace(LearningRules.PlacementPromptKey(q)))
            .ToList();
    }

    private static Question ChooseQuestionFromBank(List<Question> bank, int level, List<Question> usedQuestions)
    {
        var candidates = bank
            .Where(q => !LearningRules.IsDuplicatePlacementQuestion(q, usedQuestions))
            .ToList();

        return candidates
            .OrderBy(q => Math.Abs(q.Level - level))
            .ThenBy(q => LearningRules.PlacementPromptKey(q), StringComparer.Ordinal)
            .ThenBy(q => q.Id)
            .FirstOrDefault()
            ?? throw new RuleException("Ngân hàng câu hỏi chưa đủ 12 câu có nội dung khác nhau cho lượt kiểm tra này.");
    }

    public async Task AnswerPlacementAsync(Guid userId, Guid sessionId, Guid questionId, string answer)
    {
        await PlacementLock.WaitAsync();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var session = await db.Placements
                .Include(p => p.Answers)
                .SingleOrDefaultAsync(p => p.Id == sessionId && p.UserId == userId)
                ?? throw new RuleException("Không tìm thấy bài kiểm tra.");

            await db.Entry(session).ReloadAsync();
            await db.Entry(session).Collection(p => p.Answers).LoadAsync();

            if (session.CompletedAt.HasValue
                || session.ResultLevel.HasValue
                || session.Index >= 12
                || session.QuestionId != questionId
                || session.Answers.Any(a => a.QuestionId == questionId || a.Index == session.Index))
            {
                throw new RuleException("Câu hỏi này đã được trả lời.");
            }

            var question = await db.Questions.SingleOrDefaultAsync(q => q.Id == questionId && q.Placement)
                ?? throw new RuleException("Câu hỏi không hợp lệ.");

            var answeredIds = session.Answers.Select(a => a.QuestionId).ToList();
            var answeredQuestions = answeredIds.Count > 0
                ? await db.Questions.Where(q => answeredIds.Contains(q.Id)).ToListAsync()
                : [];

            if (LearningRules.IsDuplicatePlacementQuestion(question, answeredQuestions))
            {
                throw new RuleException("Câu hỏi có nội dung trùng lặp trong cùng phiên kiểm tra.");
            }

            var isAdvanced = string.Equals(session.Mode, "advanced", StringComparison.OrdinalIgnoreCase);
            var maxAllowedSeconds = LearningRules.AdvancedPlacementTimeLimitSeconds + LearningRules.AdvancedPlacementServerGraceSeconds;
            var timedOut = isAdvanced
                && session.QuestionStartedAtUtc.HasValue
                && (Now - session.QuestionStartedAtUtc.Value).TotalSeconds > maxAllowedSeconds;

            var correct = !timedOut && LearningRules.Correct(question, answer);

            var entry = new PlacementAnswer
            {
                SessionId = session.Id,
                Session = session,
                QuestionId = questionId,
                Index = session.Index,
                Level = session.Level,
                Correct = correct
            };

            db.PlacementAnswers.Add(entry);
            session.Index++;
            session.Level = isAdvanced
                ? LearningRules.NextAdvancedLevel(session.Level, correct)
                : LearningRules.NextLevel(session.Level, correct);

            var user = await UserAsync(userId);
            await db.Entry(user).ReloadAsync();
            user.Version = Guid.NewGuid();

            if (session.Index == 12)
            {
                session.ResultLevel = isAdvanced
                    ? LearningRules.AdvancedPlacementLevel(session.Answers)
                    : LearningRules.PlacementLevel(session.Answers);
                session.QuestionId = null;
                session.QuestionStartedAtUtc = null;
                session.CompletedAt = Now;
                user.Cefr = LearningRules.Levels[session.ResultLevel.Value - 1];
            }
            else
            {
                answeredQuestions.Add(question);
                var bank = await LoadValidPlacementBankAsync();
                var eligibleBank = isAdvanced ? bank.Where(q => q.Level >= 4).ToList() : bank;
                session.QuestionId = ChooseQuestionFromBank(eligibleBank, session.Level, answeredQuestions).Id;
                session.QuestionStartedAtUtc = Now;
            }

            try
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (DbUpdateException)
            {
                throw new RuleException("Câu hỏi này đã được trả lời.");
            }
        }
        finally
        {
            PlacementLock.Release();
        }
    }
}
