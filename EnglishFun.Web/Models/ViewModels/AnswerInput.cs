using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class AnswerInput
{
    public Guid QuestionId { get; set; }

    public Guid AttemptToken { get; set; }

    [Required, MaxLength(4000)]
    public string Answer { get; set; } = "";
}
