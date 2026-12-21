using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class VocabularyWord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(100)]
    public string Word { get; set; } = "";

    [Required, MaxLength(60)]
    public string Topic { get; set; } = "";

    [Required, MaxLength(300)]
    public string VietnameseDefinition { get; set; } = "";

    [Required, MaxLength(30)]
    public string PartOfSpeech { get; set; } = "";

    [MaxLength(60)]
    public string? Ipa { get; set; }

    [Required, MaxLength(500)]
    public string EnglishExample { get; set; } = "";

    [Required, MaxLength(500)]
    public string VietnameseTranslation { get; set; } = "";

    [Required, MaxLength(2)]
    public string Cefr { get; set; } = "A1";

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<UserVocabulary> UserVocabularies { get; set; } = [];
}
