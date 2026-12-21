using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class AdminPracticeListViewModel
{
    public List<AdminPracticeSetItemViewModel> Sets { get; set; } = [];
}

public class AdminPracticeSetItemViewModel
{
    public Guid Id { get; set; }

    public string Title { get; set; } = "";

    public string Cefr { get; set; } = "A1";

    public int DurationMinutes { get; set; }

    public int QuestionCount { get; set; }

    public int AttemptCount { get; set; }

    public bool IsArchived { get; set; }

    public DateTime CreatedAt { get; set; }
}

public class PracticeSetInputModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề đề thi.")]
    [StringLength(150, MinimumLength = 3, ErrorMessage = "Tiêu đề phải từ 3 đến 150 ký tự.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mô tả đề thi.")]
    [StringLength(1000, ErrorMessage = "Mô tả tối đa 1000 ký tự.")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn trình độ CEFR.")]
    [RegularExpression("^(A1|B1|B2)$", ErrorMessage = "Chỉ hỗ trợ trình độ A1, B1 hoặc B2.")]
    public string Cefr { get; set; } = "A1";

    [Range(5, 180, ErrorMessage = "Thời gian làm bài từ 5 đến 180 phút.")]
    public int DurationMinutes { get; set; } = 15;

    public bool IsArchived { get; set; }
}

public class AdminPracticeSetDetailViewModel
{
    public PracticeSet Set { get; set; } = null!;

    public List<PracticeQuestion> Questions { get; set; } = [];

    public int AttemptCount { get; set; }
}

public class PracticeQuestionInputModel
{
    public Guid? Id { get; set; }

    public Guid PracticeSetId { get; set; }

    [Range(1, 200, ErrorMessage = "Thứ tự câu hỏi từ 1 đến 200.")]
    public int Order { get; set; } = 1;

    [Required(ErrorMessage = "Vui lòng nhập nội dung câu hỏi.")]
    [StringLength(500, ErrorMessage = "Câu hỏi tối đa 500 ký tự.")]
    public string Prompt { get; set; } = "";

    [RegularExpression("^mcq$", ErrorMessage = "Chỉ hỗ trợ câu hỏi trắc nghiệm.")]
    public string QuestionType { get; set; } = "mcq";

    [Required(ErrorMessage = "Vui lòng nhập đáp án A.")]
    [StringLength(200)]
    public string OptionA { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập đáp án B.")]
    [StringLength(200)]
    public string OptionB { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập đáp án C.")]
    [StringLength(200)]
    public string OptionC { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập đáp án D.")]
    [StringLength(200)]
    public string OptionD { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn đáp án đúng.")]
    [StringLength(200)]
    public string CorrectAnswer { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập giải thích.")]
    [StringLength(1000)]
    public string Explanation { get; set; } = "";
}
