using System.Data;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;
namespace EnglishFun.Web.Services;

public class RuleException(string message) : Exception(message);
public class LearningService(AppDbContext db, TimeProvider clock)
{
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    public async Task<AppUser> UserAsync(Guid id) => await db.Users.SingleOrDefaultAsync(u => u.Id == id) ?? throw new RuleException("Tài khoản không còn tồn tại.");
    public async Task<Lesson> AllowedLessonAsync(Guid id, Guid userId)
    {
        var lesson = await db.Lessons.Include(l => l.Course).Include(l => l.Questions).SingleOrDefaultAsync(l => l.Id == id) ?? throw new RuleException("Không tìm thấy bài học.");
        var user = await UserAsync(userId);
        if (Array.IndexOf(LearningRules.Levels, lesson.Course.Cefr) > Array.IndexOf(LearningRules.Levels, user.Cefr)) throw new RuleException("Hãy làm bài kiểm tra đầu vào để mở khóa lộ trình này.");
        var earlier = await db.Lessons.Where(l => l.CourseId == lesson.CourseId && l.Order < lesson.Order).Select(l => l.Id).ToListAsync();
        var completed = await db.Progress.Where(p => p.UserId == userId && earlier.Contains(p.LessonId)).CountAsync();
        if (completed != earlier.Count) throw new RuleException("Hoàn thành các bài trước để mở khóa bài này."); return lesson;
    }
    public async Task<LearningRun> StartLessonAsync(Guid userId, Guid lessonId, bool review)
    {
        var lesson = await AllowedLessonAsync(lessonId, userId); if (lesson.Questions.Count == 0) throw new RuleException("Bài học đang được chuẩn bị. Hãy chọn bài khác.");
        if (review && !await db.Progress.AnyAsync(p => p.UserId == userId && p.LessonId == lessonId)) throw new RuleException("Chỉ ôn tập bài đã hoàn thành.");
        var run = new LearningRun { UserId = userId, LessonId = lessonId, IsReview = review }; db.LearningRuns.Add(run); await db.SaveChangesAsync(); return run;
    }
    public async Task AnswerAsync(Guid userId, Guid runId, AnswerInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var run = await db.LearningRuns.Include(r => r.Lesson).ThenInclude(l => l.Questions).SingleOrDefaultAsync(r => r.Id == runId && r.UserId == userId) ?? throw new RuleException("Không tìm thấy lượt học.");
        if (await db.LessonAttempts.AnyAsync(a => a.Id == input.AttemptToken && a.RunId == run.Id)) return;
        if (run.CompletedAt != null) throw new RuleException("Lượt học đã hoàn thành.");
        var questions = run.Lesson.Questions.OrderBy(q => q.Prompt).ThenBy(q => q.Id).ToList();
        if (run.Index >= questions.Count || questions[run.Index].Id != input.QuestionId || run.AttemptToken != input.AttemptToken) throw new RuleException("Câu hỏi đã thay đổi. Vui lòng tải lại trang.");
        var user = await UserAsync(userId); LearningRules.Refill(user, Now);
        if (user.Hearts == 0 && !run.IsReview) throw new RuleException("Bạn đã hết tim. Hãy ôn bài đã hoàn thành hoặc đợi tim hồi sau 30 phút.");
        var question = questions[run.Index]; var correct = LearningRules.Correct(question, input.Answer);
        db.LessonAttempts.Add(new() { Id = input.AttemptToken, RunId = run.Id, QuestionId = question.Id, Correct = correct });
        run.AttemptToken = Guid.NewGuid(); run.LastCorrect = correct; run.Feedback = question.Explanation;
        if (correct) run.Index++; else if (!run.IsReview) { if (user.Hearts == 5) user.HeartUpdatedAt = Now; user.Hearts--; }
        if (run.Index == questions.Count)
        {
            if (run.IsReview)
            {
                if (user.LastReviewAt.HasValue && Now - user.LastReviewAt.Value < TimeSpan.FromMinutes(30)) throw new RuleException("Mỗi 30 phút chỉ nhận tim ôn tập một lần.");
                if (user.Hearts < 5) { user.Hearts++; run.HeartsRestored = 1; user.LastReviewAt = Now; }
            }
            else if (!await db.Progress.AnyAsync(p => p.UserId == userId && p.LessonId == run.LessonId))
            {
                db.Progress.Add(new() { UserId = userId, LessonId = run.LessonId, CompletedAt = Now }); user.Xp += 30; run.XpAwarded = 30; LearningRules.Study(user, Now); db.XpEvents.Add(new() { UserId = userId, Amount = 30, CreatedAt = Now });
            }
            run.CompletedAt = Now;
        }
        await db.SaveChangesAsync(); await transaction.CommitAsync();
    }
    public async Task<PlacementSession> StartPlacementAsync(Guid userId)
    {
        var question = await ChooseQuestionAsync(3, []); var session = new PlacementSession { UserId = userId, QuestionId = question.Id }; db.Placements.Add(session); await db.SaveChangesAsync(); return session;
    }
    private async Task<Question> ChooseQuestionAsync(int level, List<Guid> used) => await db.Questions.Where(q => q.Placement && q.Level == level && !used.Contains(q.Id)).OrderBy(q => q.Prompt).FirstOrDefaultAsync() ?? throw new RuleException("Ngân hàng câu hỏi chưa đủ cho lượt kiểm tra này.");
    public async Task AnswerPlacementAsync(Guid userId, Guid sessionId, Guid questionId, string answer)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var session = await db.Placements.Include(p => p.Answers).SingleOrDefaultAsync(p => p.Id == sessionId && p.UserId == userId) ?? throw new RuleException("Không tìm thấy bài kiểm tra.");
        if (session.CompletedAt.HasValue || session.QuestionId != questionId) throw new RuleException("Câu hỏi này đã được trả lời.");
        var question = await db.Questions.SingleAsync(q => q.Id == questionId); var correct = LearningRules.Correct(question, answer);
        var entry = new PlacementAnswer { SessionId = session.Id, Session = session, QuestionId = questionId, Index = session.Index, Level = session.Level, Correct = correct }; db.PlacementAnswers.Add(entry); session.Index++; session.Level = LearningRules.NextLevel(session.Level, correct);
        // Updating the user also protects concurrent submissions with optimistic concurrency.
        var user = await UserAsync(userId); user.Version = Guid.NewGuid();
        if (session.Index == 12) { session.ResultLevel = LearningRules.PlacementLevel(session.Answers); session.QuestionId = null; session.CompletedAt = Now; user.Cefr = LearningRules.Levels[session.ResultLevel.Value - 1]; }
        else session.QuestionId = (await ChooseQuestionAsync(session.Level, session.Answers.Select(a => a.QuestionId).ToList())).Id;
        await db.SaveChangesAsync(); await transaction.CommitAsync();
    }
}
