using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

/// <summary>
/// Lưu điểm kỷ lục và bảng xếp hạng riêng biệt (độc lập với điểm XP) cho Mini-game Đua Từ 60 Giây (Word Sprint).
/// Chấm điểm & kiểm tra thời gian hoàn toàn ở máy chủ để chống sửa điểm phía trình duyệt.
/// </summary>
public class WordSprintScore
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public AppUser User { get; set; } = null!;

    [Required, MaxLength(20)]
    public string Mode { get; set; } = "all"; // "all" (Tổng hợp A1-C2) | "advanced" (Cao thủ B2-C2)

    public int Score { get; set; }

    public int CorrectCount { get; set; }

    public int WrongCount { get; set; }

    public int CurrentCombo { get; set; }

    public int BestCombo { get; set; }

    public int DurationSeconds { get; set; } = 60;

    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAtUtc { get; set; }

    public bool IsFinished { get; set; }
}
