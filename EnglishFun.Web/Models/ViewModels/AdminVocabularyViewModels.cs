using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public record AdminVocabularyListModel(
    List<VocabularyWord> Words,
    string? CurrentTopic,
    string? SearchQuery,
    int Page,
    int TotalPages,
    int TotalWords,
    List<string> Topics
);

public class VocabularyWordInputModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Từ tiếng Anh là bắt buộc.")]
    [MaxLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
    public string Word { get; set; } = "";

    [Required(ErrorMessage = "Chủ đề là bắt buộc.")]
    [MaxLength(60, ErrorMessage = "Tối đa 60 ký tự.")]
    public string Topic { get; set; } = "";

    [Required(ErrorMessage = "Nghĩa tiếng Việt là bắt buộc.")]
    [MaxLength(300, ErrorMessage = "Tối đa 300 ký tự.")]
    public string VietnameseDefinition { get; set; } = "";

    [Required(ErrorMessage = "Từ loại là bắt buộc.")]
    [MaxLength(30, ErrorMessage = "Tối đa 30 ký tự.")]
    public string PartOfSpeech { get; set; } = "";

    [MaxLength(60, ErrorMessage = "Tối đa 60 ký tự.")]
    public string? Ipa { get; set; }

    [Required(ErrorMessage = "Câu ví dụ tiếng Anh là bắt buộc.")]
    [MaxLength(500, ErrorMessage = "Tối đa 500 ký tự.")]
    public string EnglishExample { get; set; } = "";

    [Required(ErrorMessage = "Dịch nghĩa câu ví dụ là bắt buộc.")]
    [MaxLength(500, ErrorMessage = "Tối đa 500 ký tự.")]
    public string VietnameseTranslation { get; set; } = "";

    [Required(ErrorMessage = "Cấp độ CEFR là bắt buộc.")]
    [RegularExpression("^(A1|A2|B1|B2|C1|C2)$", ErrorMessage = "Cấp độ phải là A1, A2, B1, B2, C1 hoặc C2.")]
    public string Cefr { get; set; } = "A1";

    public bool IsArchived { get; set; }
}
