namespace EnglishFun.Web.Models;

public class CoachJobViewModel
{
    public Guid Id { get; set; }
    public string Status { get; set; } = "Pending";
    public string Kind { get; set; } = "writing";
    public string Exam { get; set; } = "general";
    public Guid? TopicId { get; set; }
    public string? TopicTitle { get; set; }
    public string? TopicPrompt { get; set; }
    public string? InputText { get; set; }
    public long AudioSizeBytes { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? ErrorMessage { get; set; }
    public CoachResult? Result { get; set; }
    public bool IsOwner { get; set; } = true;
    public int DailyQuotaLimit { get; set; } = 5;
    public int DailyQuotaUsed { get; set; }
}

public class CoachJobSummaryItem
{
    public Guid Id { get; set; }
    public string Kind { get; set; } = "writing";
    public string Exam { get; set; } = "general";
    public Guid? TopicId { get; set; }
    public string? TopicTitle { get; set; }
    public string Status { get; set; } = "Pending";
    public string? Cefr { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? ErrorMessage { get; set; }
}

public class CoachHistoryViewModel
{
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
    public List<CoachJobSummaryItem> Items { get; set; } = [];
    public int DailyQuotaLimit { get; set; } = 5;
    public int DailyQuotaUsed { get; set; }
}
