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

public record ReviewSessionViewModel(
    int DueCount,
    ReviewCardViewModel? CurrentCard,
    int TotalSavedCount
);

public class ReviewSubmitModel
{
    [Required]
    public string Token { get; set; } = "";

    [Range(1, 4)]
    public int Rating { get; set; }
}
