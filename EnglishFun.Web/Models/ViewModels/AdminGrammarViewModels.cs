using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public record AdminGrammarListModel(
    List<GrammarTopic> Topics,
    int TotalQuestions,
    int TotalAttempts
);

public class GrammarTopicInputModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Tiêu đề chủ điểm là bắt buộc.")]
    [MaxLength(150, ErrorMessage = "Tối đa 150 ký tự.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Cấp độ CEFR là bắt buộc.")]
    [RegularExpression("^(A1|A2|B1|B2|C1|C2)$", ErrorMessage = "Cấp độ phải là A1, A2, B1, B2, C1 hoặc C2.")]
    public string Cefr { get; set; } = "A1";

    [Required(ErrorMessage = "Tóm tắt là bắt buộc.")]
    [MaxLength(300, ErrorMessage = "Tối đa 300 ký tự.")]
    public string Summary { get; set; } = "";

    [Required(ErrorMessage = "Giải thích ngữ pháp chi tiết là bắt buộc.")]
    public string Explanation { get; set; } = "";

    [Required(ErrorMessage = "Ví dụ là bắt buộc.")]
    public string Examples { get; set; } = "";

    [Range(1, 1000, ErrorMessage = "Thứ tự phải từ 1 đến 1000.")]
    public int Order { get; set; } = 1;

    public bool IsArchived { get; set; }
}

public class GrammarQuestionInputModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Chủ điểm ngữ pháp là bắt buộc.")]
    public Guid TopicId { get; set; }

    [Required(ErrorMessage = "Nội dung câu hỏi là bắt buộc.")]
    [MaxLength(500, ErrorMessage = "Tối đa 500 ký tự.")]
    public string Prompt { get; set; } = "";

    [Required(ErrorMessage = "Các phương án lựa chọn là bắt buộc (JSON array gồm 4 lựa chọn).")]
    public string OptionsJson { get; set; } = "[]";

    [Required(ErrorMessage = "Đáp án đúng là bắt buộc.")]
    [MaxLength(200, ErrorMessage = "Tối đa 200 ký tự.")]
    public string Answer { get; set; } = "";

    [Required(ErrorMessage = "Giải thích đáp án là bắt buộc.")]
    [MaxLength(1000, ErrorMessage = "Tối đa 1000 ký tự.")]
    public string Explanation { get; set; } = "";

    [Range(1, 1000, ErrorMessage = "Thứ tự câu hỏi phải từ 1 đến 1000.")]
    public int Order { get; set; } = 1;
}
