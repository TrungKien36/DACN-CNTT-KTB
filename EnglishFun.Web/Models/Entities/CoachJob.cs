using System.ComponentModel.DataAnnotations;

namespace EnglishFun.Web.Models;

public class CoachJob
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;

    [Required, MaxLength(64)]
    public string Nonce { get; set; } = "";

    [Required, MaxLength(20)]
    public string Kind { get; set; } = "writing"; // "writing" | "speaking"

    [Required, MaxLength(20)]
    public string Exam { get; set; } = "general"; // "general" | "ielts" | "toeic"

    public Guid? TopicId { get; set; }

    [MaxLength(10000)]
    public string? InputText { get; set; }

    [MaxLength(260)]
    public string? AudioRelativePath { get; set; }

    [MaxLength(50)]
    public string? AudioContentType { get; set; }

    public long AudioSizeBytes { get; set; }

    [Required, MaxLength(20)]
    public string Status { get; set; } = "Pending"; // "Pending" | "Processing" | "Succeeded" | "Failed"

    public int RetryCount { get; set; }

    [MaxLength(64)]
    public string? LeaseToken { get; set; }

    public DateTime? LeaseExpiresAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? StartedAtUtc { get; set; }

    public DateTime? CompletedAtUtc { get; set; }

    [MaxLength(2000)]
    public string? ErrorMessage { get; set; }

    // Full structured result snapshot (CoachResult) persisted upon completion
    public string? ResultJson { get; set; }

    // When audio blob or older content was cleaned per retention policy
    public DateTime? CleanedAtUtc { get; set; }

    [ConcurrencyCheck]
    public Guid Version { get; set; } = Guid.NewGuid();
}
