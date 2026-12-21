using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class ProfileViewModel
{
    public Guid UserId { get; set; }

    public string Name { get; set; } = "";

    public string Email { get; set; } = "";

    public string Cefr { get; set; } = "A1";

    public string Role { get; set; } = "Student";

    public int Xp { get; set; }

    public int Hearts { get; set; }

    public int Streak { get; set; }

    public int DailyXpEarned { get; set; }

    public int DailyXpGoal { get; set; } = 60;

    public int CompletedLessonsCount { get; set; }

    public int TotalLessonsCount { get; set; }

    public int SavedWordsCount { get; set; }

    public int CoachEvaluationsCount { get; set; }

    public Dictionary<string, int> SkillScores { get; set; } = new()
    {
        ["Grammar"] = 60,
        ["Vocabulary"] = 60,
        ["Reading"] = 60,
        ["Writing"] = 60,
        ["Speaking"] = 60
    };

    public List<(string DateLabel, int Count)> ActivityHeatmap { get; set; } = [];

    public UpdateNameInputModel UpdateName { get; set; } = new();

    public ChangePasswordInputModel ChangePassword { get; set; } = new();
}

public class UpdateNameInputModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ và tên.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên phải từ 2 đến 100 ký tự.")]
    public string Name { get; set; } = "";
}

public class ChangePasswordInputModel
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới.")]
    [StringLength(100, MinimumLength = 12, ErrorMessage = "Mật khẩu mới phải có ít nhất 12 ký tự.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu mới.")]
    [DataType(DataType.Password)]
    [Compare("NewPassword", ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    public string ConfirmPassword { get; set; } = "";
}
