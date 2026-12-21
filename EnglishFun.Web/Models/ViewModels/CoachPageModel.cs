namespace EnglishFun.Web.Models;

public record CoachPageModel(
    CoachInput Input,
    CoachResult? Result = null,
    Guid? JobId = null,
    string? JobStatus = null,
    int DailyQuotaLimit = 5,
    int DailyQuotaUsed = 0,
    IReadOnlyList<CoachTopic>? Topics = null
);
