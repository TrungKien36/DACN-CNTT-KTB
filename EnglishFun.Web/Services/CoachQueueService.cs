using System.Text.Json;
using System.Text.RegularExpressions;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EnglishFun.Web.Services;

public class CoachQueueService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly TimeProvider _clock;
    private readonly IDataProtector _nonceProtector;
    private readonly ILogger<CoachQueueService> _logger;

    public CoachQueueService(
        AppDbContext db,
        IConfiguration config,
        TimeProvider clock,
        IDataProtectionProvider dataProtection,
        ILogger<CoachQueueService> logger)
    {
        _db = db;
        _config = config;
        _clock = clock;
        _nonceProtector = dataProtection.CreateProtector("EnglishFun.Coach.Nonce.v1");
        _logger = logger;
    }

    public int GetDailyQuotaLimit()
    {
        var configured = _config.GetValue<int?>("Coach:DailyQuota") ?? 5;
        return Math.Clamp(configured, 1, 100);
    }

    public int GetContentRetentionDays()
    {
        var configured = _config.GetValue<int?>("Coach:ContentRetentionDays") ?? 7;
        return Math.Clamp(configured, 1, 365);
    }

    public string CreateProtectedNonceToken(Guid userId)
    {
        var rawNonce = Guid.NewGuid().ToString("N");
        var expiresAt = _clock.GetUtcNow().UtcDateTime.AddMinutes(30);
        var payload = $"{userId:D}:{rawNonce}:{expiresAt:O}";
        return _nonceProtector.Protect(payload);
    }

    public string ValidateAndExtractNonce(Guid userId, string? protectedToken)
    {
        if (string.IsNullOrWhiteSpace(protectedToken))
        {
            throw new ArgumentException("Mã xác thực giao dịch (nonce) không được để trống.", nameof(protectedToken));
        }

        // Bounded token length check to prevent memory abuse
        if (protectedToken.Length > 2048)
        {
            throw new ArgumentException("Mã xác thực giao dịch vượt quá độ dài quy định.", nameof(protectedToken));
        }

        string payload;
        try
        {
            payload = _nonceProtector.Unprotect(protectedToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to unprotect coach nonce token.");
            throw new ArgumentException("Mã xác thực giao dịch (nonce) không hợp lệ hoặc đã bị chỉnh sửa.", nameof(protectedToken));
        }

        var parts = payload.Split(':');
        if (parts.Length < 3)
        {
            throw new ArgumentException("Cấu trúc mã xác thực giao dịch không hợp lệ.", nameof(protectedToken));
        }

        if (!Guid.TryParse(parts[0], out var tokenUserId) || tokenUserId != userId)
        {
            throw new ArgumentException("Mã xác thực giao dịch không thuộc về người dùng hiện tại.", nameof(protectedToken));
        }

        var rawNonce = parts[1];
        if (string.IsNullOrWhiteSpace(rawNonce) || rawNonce.Length < 16 || rawNonce.Length > 64)
        {
            throw new ArgumentException("Mã nonce trích xuất không đúng định dạng.", nameof(protectedToken));
        }

        var expiresStr = string.Join(':', parts.Skip(2));
        if (!DateTime.TryParse(expiresStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out var expiresAt)
            || _clock.GetUtcNow().UtcDateTime > expiresAt)
        {
            throw new ArgumentException("Mã xác thực giao dịch đã hết hạn. Hãy làm mới trang.", nameof(protectedToken));
        }

        return rawNonce;
    }

    public async Task<int> GetDailyQuotaUsedAsync(Guid userId, CancellationToken ct = default)
    {
        var today = _clock.GetUtcNow().UtcDateTime.Date;
        return await _db.CoachQuotaSlots
            .AsNoTracking()
            .CountAsync(s => s.UserId == userId && s.DateUtc == today, ct);
    }

    public async Task ResetDailyQuotaAsync(Guid userId, CancellationToken ct = default)
    {
        var today = _clock.GetUtcNow().UtcDateTime.Date;
        var slots = await _db.CoachQuotaSlots
            .Where(s => s.UserId == userId && s.DateUtc == today)
            .ToListAsync(ct);

        if (slots.Count > 0)
        {
            _db.CoachQuotaSlots.RemoveRange(slots);
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<List<CoachTopic>> GetActiveTopicsAsync(string kind, CancellationToken ct = default)
    {
        var normalizedKind = kind == "speaking" ? "speaking" : "writing";
        return await _db.CoachTopics
            .AsNoTracking()
            .Where(t => t.IsActive && t.Kind == normalizedKind)
            .OrderBy(t => t.Order)
            .ThenBy(t => t.Title)
            .ToListAsync(ct);
    }

    public Task<CoachJob> SubmitWritingJobAsync(
        Guid userId,
        string rawNonce,
        string exam,
        string text,
        CancellationToken ct = default)
        => SubmitTextJobAsync(userId, rawNonce, "writing", exam, text, ct);

    private static readonly Regex VietnameseDiacriticRegex = new(
        @"[ăâđêôơưáàảãạấầẩẫậắằẳẵặéèẻẽẹếềểễệíìỉĩịóòỏõọốồổỗộớờởỡợúùủũụứừửữựýỳỷỹỵ]",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex EnglishWordRegex = new(
        @"\b[A-Za-z]{2,}\b",
        RegexOptions.Compiled);

    private static readonly Regex PromptInjectionRegex = new(
        @"(?:ignore\s+(?:all\s+|previous\s+)?instructions|forget\s+(?:all\s+|your\s+)?instructions|system\s+prompt|bỏ\s+qua\s+hướng\s+dẫn|viết\s+cho\s+tôi\s+bài)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly HashSet<string> CommonUnaccentedVietnameseWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "nhung", "khong", "duoc", "nguoi", "truong", "chuyen", "nganh", "thay", "giao", "vien", "tieng", "viet", "chung", "minh"
    };

    public static void ValidateEnglishLearningText(string text, int minEnglishWords = 3)
    {
        if (PromptInjectionRegex.IsMatch(text))
        {
            throw new ArgumentException("Nội dung chứa câu lệnh điều khiển không hợp lệ. Vui lòng chỉ nhập bài viết hoặc câu tiếng Anh hợp lệ.", nameof(text));
        }

        if (VietnameseDiacriticRegex.IsMatch(text))
        {
            throw new ArgumentException("Hệ thống phát hiện văn bản bằng tiếng Việt. Vui lòng nhập bằng tiếng Anh để AI phản hồi.", nameof(text));
        }

        var words = EnglishWordRegex.Matches(text).Select(m => m.Value).ToList();
        if (words.Count < minEnglishWords)
        {
            throw new ArgumentException($"Nội dung cần chứa ít nhất {minEnglishWords} từ tiếng Anh hợp lệ (không chấp nhận chuỗi chỉ gồm số hoặc ký tự vô nghĩa).", nameof(text));
        }

        var vnWordHits = words.Count(w => CommonUnaccentedVietnameseWords.Contains(w));
        if (vnWordHits >= 2 && vnWordHits * 3 >= words.Count)
        {
            throw new ArgumentException("Hệ thống phát hiện văn bản tiếng Việt không dấu. Vui lòng nhập bằng tiếng Anh.", nameof(text));
        }
    }

    public async Task<CoachJob> SubmitTextJobAsync(
        Guid userId,
        string rawNonce,
        string kind,
        string exam,
        string text,
        CancellationToken ct = default,
        Guid? topicId = null)
    {
        if (kind is not ("writing" or "speaking"))
        {
            throw new ArgumentException("Loại kỹ năng không hợp lệ.", nameof(kind));
        }

        var validExams = new[] { "general", "ielts", "toeic" };
        if (!validExams.Contains(exam))
        {
            throw new ArgumentException("Mục tiêu bài thi không hợp lệ.", nameof(exam));
        }

        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < 10 || text.Length > 10000)
        {
            throw new ArgumentException("Nội dung bài viết cần từ 10 đến 10.000 ký tự.", nameof(text));
        }

        ValidateEnglishLearningText(text);

        if (string.IsNullOrWhiteSpace(rawNonce) || rawNonce.Length > 64)
        {
            throw new ArgumentException("Mã giao dịch (nonce) không hợp lệ hoặc quá độ dài cho phép (tối đa 64 ký tự).", nameof(rawNonce));
        }

        Guid? validatedTopicId = null;
        if (topicId.HasValue && await _db.CoachTopics.AnyAsync(t => t.Id == topicId.Value && t.IsActive, ct))
        {
            validatedTopicId = topicId.Value;
        }

        return await ReserveQuotaAndCreateJobAsync(
            userId: userId,
            nonce: rawNonce.Trim(),
            kind: kind,
            exam: exam,
            inputText: text.Trim(),
            audioRelativePath: null,
            audioContentType: null,
            audioSizeBytes: 0,
            ct: ct,
            topicId: validatedTopicId
        );
    }

    public async Task<CoachJob> SubmitAudioJobAsync(
        Guid userId,
        string rawNonce,
        string exam,
        IFormFile audio,
        string dataDirectory,
        CancellationToken ct = default,
        Guid? topicId = null)
    {
        var validExams = new[] { "general", "ielts", "toeic" };
        if (!validExams.Contains(exam))
        {
            throw new ArgumentException("Mục tiêu bài thi không hợp lệ.", nameof(exam));
        }

        if (string.IsNullOrWhiteSpace(rawNonce) || rawNonce.Length > 64)
        {
            throw new ArgumentException("Mã giao dịch (nonce) không hợp lệ hoặc quá độ dài cho phép (tối đa 64 ký tự).", nameof(rawNonce));
        }

        var allowedContentTypes = new[] { "audio/webm", "audio/wav", "audio/mpeg", "audio/mp4", "audio/ogg" };
        if (audio == null || audio.Length == 0 || audio.Length > 10 * 1024 * 1024 || !allowedContentTypes.Contains(audio.ContentType))
        {
            throw new ArgumentException("Tệp âm thanh không hợp lệ hoặc vượt quá dung lượng tối đa 10 MB.", nameof(audio));
        }

        var normalizedNonce = rawNonce.Trim();

        // Idempotency fast path check: if job with nonce already exists for user, return it
        var existingJob = await _db.CoachJobs
            .AsNoTracking()
            .SingleOrDefaultAsync(j => j.UserId == userId && j.Nonce == normalizedNonce, ct);
        if (existingJob != null)
        {
            return existingJob;
        }

        var extension = audio.ContentType switch
        {
            "audio/webm" => ".webm",
            "audio/wav" => ".wav",
            "audio/mpeg" => ".mp3",
            "audio/mp4" => ".m4a",
            "audio/ogg" => ".ogg",
            _ => ".wav"
        };

        var stagingDir = Path.Combine(dataDirectory, "coach-audio");
        Directory.CreateDirectory(stagingDir);

        var tempJobId = Guid.NewGuid();
        var fileName = $"{tempJobId:N}{extension}";
        var fullPath = Path.Combine(stagingDir, fileName);
        var relativePath = Path.Combine("coach-audio", fileName);

        await using (var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await audio.CopyToAsync(fileStream, ct);
        }

        try
        {
            Guid? validatedTopicId = null;
            if (topicId.HasValue && await _db.CoachTopics.AnyAsync(t => t.Id == topicId.Value && t.IsActive, ct))
            {
                validatedTopicId = topicId.Value;
            }

            var job = await ReserveQuotaAndCreateJobAsync(
                userId: userId,
                nonce: normalizedNonce,
                kind: "speaking",
                exam: exam,
                inputText: null,
                audioRelativePath: relativePath,
                audioContentType: audio.ContentType,
                audioSizeBytes: audio.Length,
                ct: ct,
                predefinedJobId: tempJobId,
                topicId: validatedTopicId
            );

            // Audio duplicate race fix: if job returned is an existing raced job with different ID,
            // delete the staged orphaned file immediately!
            if (job.Id != tempJobId && File.Exists(fullPath))
            {
                try
                {
                    File.Delete(fullPath);
                }
                catch
                {
                    _logger.LogWarning("Failed to clean an orphaned staged audio file.");
                }
            }

            return job;
        }
        catch
        {
            if (File.Exists(fullPath))
            {
                try { File.Delete(fullPath); } catch { /* ignore cleanup error */ }
            }
            throw;
        }
    }

    private async Task<CoachJob> ReserveQuotaAndCreateJobAsync(
        Guid userId,
        string nonce,
        string kind,
        string exam,
        string? inputText,
        string? audioRelativePath,
        string? audioContentType,
        long audioSizeBytes,
        CancellationToken ct,
        Guid? predefinedJobId = null,
        Guid? topicId = null)
    {
        var dailyLimit = GetDailyQuotaLimit();
        var nowUtc = _clock.GetUtcNow().UtcDateTime;
        var today = nowUtc.Date;

        for (var attempt = 0; attempt < 3; attempt++)
        {
            // 1. Double submit fast path: same nonce for same user returns existing job
            var existing = await _db.CoachJobs
                .SingleOrDefaultAsync(j => j.UserId == userId && j.Nonce == nonce, ct);
            if (existing != null)
            {
                return existing;
            }

            // 2. Count slots used today
            var usedSlots = await _db.CoachQuotaSlots
                .CountAsync(s => s.UserId == userId && s.DateUtc == today, ct);

            if (usedSlots >= dailyLimit)
            {
                throw new InvalidOperationException($"Bạn đã sử dụng hết hạn mức {dailyLimit} lượt đánh giá hôm nay. Hãy quay lại vào ngày mai.");
            }

            var nextSlotIndex = usedSlots + 1;
            var jobId = predefinedJobId ?? Guid.NewGuid();

            var job = new CoachJob
            {
                Id = jobId,
                UserId = userId,
                Nonce = nonce,
                Kind = kind,
                Exam = exam,
                TopicId = topicId,
                InputText = inputText,
                AudioRelativePath = audioRelativePath,
                AudioContentType = audioContentType,
                AudioSizeBytes = audioSizeBytes,
                Status = "Pending",
                CreatedAtUtc = nowUtc,
                Version = Guid.NewGuid()
            };

            var slot = new CoachQuotaSlot
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                DateUtc = today,
                SlotIndex = nextSlotIndex,
                JobId = jobId,
                ReservedAtUtc = nowUtc
            };

            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                _db.CoachJobs.Add(job);
                _db.CoachQuotaSlots.Add(slot);
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return job;
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync(ct);
                _db.ChangeTracker.Clear();

                // Check if race was on (UserId, Nonce)
                var racedJob = await _db.CoachJobs
                    .AsNoTracking()
                    .SingleOrDefaultAsync(j => j.UserId == userId && j.Nonce == nonce, ct);
                if (racedJob != null)
                {
                    return racedJob;
                }

                // If race was on SlotIndex, retry reservation loop
            }
        }

        throw new InvalidOperationException("Không thể giữ chỗ hạn mức do tranh chấp đồng thời cao. Hãy thử lại.");
    }

    public async Task<CoachJobViewModel?> GetJobViewModelForOwnerAsync(
        Guid jobId,
        Guid userId,
        CancellationToken ct = default)
    {
        var job = await _db.CoachJobs
            .AsNoTracking()
            .SingleOrDefaultAsync(j => j.Id == jobId, ct);

        if (job == null)
        {
            return null;
        }

        if (job.UserId != userId)
        {
            return new CoachJobViewModel
            {
                Id = jobId,
                IsOwner = false
            };
        }

        CoachResult? result = null;
        if (!string.IsNullOrWhiteSpace(job.ResultJson))
        {
            try
            {
                result = JsonSerializer.Deserialize<CoachResult>(job.ResultJson);
            }
            catch
            {
                // Unparseable snapshot falls back to null result
            }
        }

        var dailyLimit = GetDailyQuotaLimit();
        var dailyUsed = await GetDailyQuotaUsedAsync(userId, ct);
        CoachTopic? topic = job.TopicId.HasValue
            ? await _db.CoachTopics.AsNoTracking().SingleOrDefaultAsync(t => t.Id == job.TopicId.Value, ct)
            : null;

        return new CoachJobViewModel
        {
            Id = job.Id,
            Status = job.Status,
            Kind = job.Kind,
            Exam = job.Exam,
            TopicId = job.TopicId,
            TopicTitle = topic?.Title,
            TopicPrompt = topic?.Prompt,
            InputText = job.InputText,
            AudioSizeBytes = job.AudioSizeBytes,
            CreatedAtUtc = job.CreatedAtUtc,
            CompletedAtUtc = job.CompletedAtUtc,
            ErrorMessage = job.ErrorMessage,
            Result = result,
            IsOwner = true,
            DailyQuotaLimit = dailyLimit,
            DailyQuotaUsed = dailyUsed
        };
    }

    public async Task<CoachHistoryViewModel> GetPagedHistoryForOwnerAsync(
        Guid userId,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 50) pageSize = 50;

        var query = _db.CoachJobs
            .AsNoTracking()
            .Where(j => j.UserId == userId);

        var totalCount = await query.CountAsync(ct);

        var jobs = await query
            .OrderByDescending(j => j.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var topicIds = jobs.Where(j => j.TopicId.HasValue).Select(j => j.TopicId!.Value).Distinct().ToList();
        var topicMap = topicIds.Count > 0
            ? await _db.CoachTopics.AsNoTracking().Where(t => topicIds.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.Title, ct)
            : new Dictionary<Guid, string>();

        var items = new List<CoachJobSummaryItem>();
        foreach (var job in jobs)
        {
            string? cefr = null;
            if (!string.IsNullOrWhiteSpace(job.ResultJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(job.ResultJson);
                    var root = doc.RootElement;
                    string? mode = null;
                    if (root.TryGetProperty("Mode", out var modeProp) || root.TryGetProperty("mode", out modeProp))
                    {
                        mode = modeProp.GetString();
                    }

                    // Finding 5: Display CEFR for live only; no demo fake grade in history!
                    if (mode == "live")
                    {
                        if (root.TryGetProperty("Cefr", out var cefrProp) || root.TryGetProperty("cefr", out cefrProp))
                        {
                            cefr = cefrProp.GetString();
                        }
                    }
                }
                catch
                {
                    // Ignore JSON parsing failure in summary
                }
            }

            items.Add(new CoachJobSummaryItem
            {
                Id = job.Id,
                Kind = job.Kind,
                Exam = job.Exam,
                TopicId = job.TopicId,
                TopicTitle = job.TopicId.HasValue && topicMap.TryGetValue(job.TopicId.Value, out var title) ? title : null,
                Status = job.Status,
                Cefr = cefr,
                CreatedAtUtc = job.CreatedAtUtc,
                CompletedAtUtc = job.CompletedAtUtc,
                ErrorMessage = job.ErrorMessage
            });
        }

        var dailyLimit = GetDailyQuotaLimit();
        var dailyUsed = await GetDailyQuotaUsedAsync(userId, ct);

        return new CoachHistoryViewModel
        {
            CurrentPage = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            Items = items,
            DailyQuotaLimit = dailyLimit,
            DailyQuotaUsed = dailyUsed
        };
    }

    public static string? GetSafeAudioPath(string dataDirectory, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;

        var baseDir = Path.GetFullPath(Path.Combine(dataDirectory, "coach-audio"));
        var fullPath = Path.GetFullPath(Path.Combine(dataDirectory, relativePath));

        var baseWithSep = baseDir.EndsWith(Path.DirectorySeparatorChar.ToString())
            ? baseDir
            : baseDir + Path.DirectorySeparatorChar;

        if (!fullPath.StartsWith(baseWithSep, StringComparison.OrdinalIgnoreCase))
        {
            return null; // Path traversal detected
        }

        return fullPath;
    }

    public async Task PruneExpiredContentAsync(string dataDirectory, CancellationToken ct = default)
    {
        var retentionDays = GetContentRetentionDays();
        var cutoff = _clock.GetUtcNow().UtcDateTime.AddDays(-retentionDays);

        var expiredJobs = await _db.CoachJobs
            .Where(j => j.CompletedAtUtc != null &&
                (j.AudioRelativePath != null || (j.CompletedAtUtc < cutoff && j.CleanedAtUtc == null)))
            .OrderBy(j => j.CompletedAtUtc)
            .Take(50)
            .ToListAsync(ct);

        if (expiredJobs.Count == 0) return;

        foreach (var job in expiredJobs)
        {
            var audioCleanedSuccessfully = true;
            if (!string.IsNullOrWhiteSpace(job.AudioRelativePath))
            {
                var fullAudioPath = GetSafeAudioPath(dataDirectory, job.AudioRelativePath);
                if (fullAudioPath != null && File.Exists(fullAudioPath))
                {
                    try
                    {
                        File.Delete(fullAudioPath);
                    }
                    catch
                    {
                        audioCleanedSuccessfully = false;
                        _logger.LogWarning("Failed to delete a retained coach audio file.");
                    }
                }

                if (audioCleanedSuccessfully)
                {
                    job.AudioRelativePath = null;
                }
            }

            // Only mark CleanedAtUtc and clear content if file cleanup succeeded
            if (audioCleanedSuccessfully && job.CompletedAtUtc < cutoff && job.CleanedAtUtc == null)
            {
                job.InputText = null;
                // Finding 4: Clear result snapshot (including Transcript and Rewrite) after 7 days
                job.ResultJson = null;
                job.CleanedAtUtc = _clock.GetUtcNow().UtcDateTime;
            }
        }

        await _db.SaveChangesAsync(ct);
    }
}
