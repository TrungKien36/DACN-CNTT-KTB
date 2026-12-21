namespace EnglishFun.Web.Models;

public record CoachResult(
    string Mode,
    string? Cefr,
    double? EstimatedBand,
    Dictionary<string, double?> Scores,
    List<Correction> Feedback,
    string Rewrite,
    string Disclaimer,
    string? Transcript = null
);

public record RoleplayTurnResult(
    string Mode,
    string Reply,
    string? Correction,
    string? Suggestion,
    string FollowUpQuestion
);
