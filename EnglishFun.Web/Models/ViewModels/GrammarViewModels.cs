using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public record GrammarListViewModel(
    List<GrammarTopic> Topics,
    Dictionary<Guid, GrammarAttemptSummary> UserAttempts
);

public record GrammarAttemptSummary(
    int BestScore,
    int Total,
    int Percentage,
    DateTime LastAttemptAt
);

public record GrammarStudyViewModel(
    GrammarTopic Topic,
    int QuestionCount,
    GrammarAttemptSummary? PreviousAttempt
);

public record GrammarPracticeQuestionItem(
    Guid QuestionId,
    int Order,
    string Prompt,
    List<string> Options
);

public record GrammarPracticeViewModel(
    Guid TopicId,
    string TopicTitle,
    string Cefr,
    string Token,
    List<GrammarPracticeQuestionItem> Questions
);

public class GrammarSubmitModel
{
    [Required]
    public string Token { get; set; } = "";

    public Dictionary<Guid, string> Answers { get; set; } = new();
}

public record GrammarQuestionResultItem(
    Guid QuestionId,
    int Order,
    string Prompt,
    string UserAnswer,
    string CorrectAnswer,
    bool IsCorrect,
    string Explanation
);

public record GrammarResultViewModel(
    Guid AttemptId,
    Guid TopicId,
    string TopicTitle,
    string Cefr,
    int Score,
    int Total,
    int Percentage,
    DateTime CreatedAt,
    List<GrammarQuestionResultItem> Details
);
