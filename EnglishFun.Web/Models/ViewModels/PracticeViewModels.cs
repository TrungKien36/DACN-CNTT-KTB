using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class PracticeSetListViewModel
{
    public List<PracticeSetCardViewModel> Sets { get; set; } = [];
}

public class PracticeSetCardViewModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";

    public string Description { get; set; } = "";

    public string Cefr { get; set; } = "A1";

    public int DurationMinutes { get; set; }

    public int QuestionCount { get; set; }

    public bool HasAttempt { get; set; }

    public int? BestScore { get; set; }

    public int? TotalQuestions { get; set; }

    public DateTime? LastAttemptAt { get; set; }
}

public class PracticeTakeViewModel
{
    public Guid AttemptId { get; set; }

    public string PracticeSetTitle { get; set; } = "";

    public string Cefr { get; set; } = "A1";

    public int RemainingSeconds { get; set; }

    public DateTime DeadlineUtc { get; set; }

    public string Token { get; set; } = "";

    public List<PracticeQuestionTakeItem> Questions { get; set; } = [];
}

public class PracticeQuestionTakeItem
{
    public Guid QuestionId { get; set; }

    public int Order { get; set; }

    public string Prompt { get; set; } = "";

    public string QuestionType { get; set; } = "mcq";

    public List<string> Options { get; set; } = [];

    public string? SelectedAnswer { get; set; }
}

public class PracticeAnswerSaveInput
{
    [Required]
    public Guid AttemptId { get; set; }

    [Required]
    public Guid QuestionId { get; set; }

    public string? SelectedAnswer { get; set; }

    [Required]
    public string Token { get; set; } = "";
}

public class PracticeSubmitInput
{
    [Required]
    public Guid AttemptId { get; set; }

    [Required]
    public string Token { get; set; } = "";
}

public class PracticeResultViewModel
{
    public Guid AttemptId { get; set; }

    public string PracticeSetTitle { get; set; } = "";

    public string Cefr { get; set; } = "A1";

    public int Score { get; set; }

    public int TotalQuestions { get; set; }

    public int Percentage => TotalQuestions > 0 ? (int)Math.Round((double)Score * 100 / TotalQuestions) : 0;

    public string Status { get; set; } = "Submitted";

    public DateTime CompletedAt { get; set; }

    public List<PracticeQuestionResultItem> Questions { get; set; } = [];
}

public class PracticeQuestionResultItem
{
    public Guid QuestionId { get; set; }

    public int Order { get; set; }

    public string Prompt { get; set; } = "";

    public List<string> Options { get; set; } = [];

    public string? SelectedAnswer { get; set; }

    public string CorrectAnswer { get; set; } = "";

    public string Explanation { get; set; } = "";

    public bool IsCorrect => string.Equals(SelectedAnswer?.Trim(), CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
}
