using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public record ReviewCardViewModel(
    Guid WordId,
    string Word,
    string? Ipa,
    string PartOfSpeech,
    string EnglishExample,
    string VietnameseDefinition,
    string VietnameseTranslation,
    string Topic,
    string Cefr,
    int ReviewCount,
    double CurrentInterval,
    string Token
);

public record SavedWordReviewItemViewModel(
    Guid WordId,
    string Word,
    string? Ipa,
    string PartOfSpeech,
    string Cefr,
    string Topic,
    string VietnameseDefinition,
    string EnglishExample,
    string VietnameseTranslation,
    int ReviewCount,
    double IntervalDays,
    DateTime DueAtUtc,
    bool IsDue
);

public record ReviewSessionViewModel(
    int DueCount,
    ReviewCardViewModel? CurrentCard,
    int TotalSavedCount,
    IReadOnlyList<SavedWordReviewItemViewModel>? SavedWords = null,
    DateTime? ServerNowUtc = null
);

public class ReviewSubmitModel
{
    [Required]
    public string Token { get; set; } = "";

    [Range(1, 4)]
    public int Rating { get; set; }
}
