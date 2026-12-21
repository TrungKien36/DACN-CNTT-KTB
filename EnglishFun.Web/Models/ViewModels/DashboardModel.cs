namespace EnglishFun.Web.Models;

public record DailyQuestItem(
    string Key,
    string Icon,
    string Title,
    string Description,
    int Current,
    int Target,
    int XpReward,
    bool IsCompleted,
    bool IsClaimed,
    string ActionController,
    string ActionName,
    string ActionLabel
);

public record GamificationBadge(
    string Icon,
    string Title,
    string Requirement,
    bool IsUnlocked
);

public record RankTierInfo(
    int TierLevel,
    string Title,
    string Icon,
    int CurrentXp,
    int CurrentFloorXp,
    int NextTargetXp,
    int ProgressPercent
);

public record GamificationSummary(
    RankTierInfo Rank,
    List<DailyQuestItem> DailyQuests,
    List<GamificationBadge> Badges,
    int DailyXpEarned,
    int DailyXpGoal,
    int CompletedQuestsCount,
    int ClaimedQuestsCount,
    int Coins = 50,
    int StreakFreezes = 0
);

public record DashboardModel(
    AppUser User,
    List<Course> Courses,
    HashSet<Guid> Completed,
    Guid SelectedCourse,
    int DueReviewCount = 0,
    int SavedWordCount = 0,
    GamificationSummary? Gamification = null
);
