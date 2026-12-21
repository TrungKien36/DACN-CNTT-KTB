namespace EnglishFun.Web.Models;

public enum HistoryFilterType
{
    All,
    Lesson,
    Placement,
    Grammar,
    Practice
}

public class HistoryItemViewModel
{
    public Guid Id { get; set; }

    public HistoryFilterType Category { get; set; }

    public string Title { get; set; } = "";

    public string Subtitle { get; set; } = "";

    public string? Tag { get; set; }

    public string ResultSummary { get; set; } = "";

    public DateTime CompletedAt { get; set; }

    public string? ActionUrl { get; set; }

    public string ActionLabel { get; set; } = "Xem chi tiết";
}

public class UnifiedHistoryViewModel
{
    public HistoryFilterType CurrentFilter { get; set; } = HistoryFilterType.All;

    public int CurrentPage { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalCount { get; set; }

    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);

    public bool HasPreviousPage => CurrentPage > 1;

    public bool HasNextPage => CurrentPage < TotalPages;

    public List<HistoryItemViewModel> Items { get; set; } = [];

    // Stats
    public int TotalLessonsCompleted { get; set; }

    public int TotalPlacementsCompleted { get; set; }

    public int TotalGrammarCompleted { get; set; }

    public int TotalPracticeCompleted { get; set; }
}
