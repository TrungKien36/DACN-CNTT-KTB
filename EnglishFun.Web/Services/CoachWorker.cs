using System.Text.Json;
using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EnglishFun.Web.Services;

public class CoachWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly TimeProvider _clock;
    private readonly ILogger<CoachWorker> _logger;
    private readonly SemaphoreSlim _concurrencyLock = new(1, 1);

    private static readonly HashSet<string> AllowedRuleMessages = new(StringComparer.Ordinal)
    {
        "Cần tệp âm thanh hợp lệ, tối đa 10 MB.",
        "Chưa cấu hình dịch vụ chuyển giọng nói. Bạn có thể luyện bằng văn bản; hệ thống sẽ không tự tạo transcript.",
        "Bản thử không gửi âm thanh tới dịch vụ AI. Bạn có thể luyện bằng văn bản.",
        "Định dạng âm thanh không được hỗ trợ.",
        "Không nhận diện được lời nói tiếng Anh rõ ràng từ bản ghi âm. Hãy nói to, rõ bằng tiếng Anh (ít nhất 3 từ) gần micro hơn hoặc nhập văn bản ở ô phía trên."
    };

    public CoachWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        IHostEnvironment env,
        TimeProvider clock,
        ILogger<CoachWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _config = config;
        _env = env;
        _clock = clock;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var retentionCheckInterval = TimeSpan.FromHours(1);
        var lastRetentionCheck = DateTime.MinValue;

        while (!stoppingToken.IsCancellationRequested)
        {
            var processedAny = false;
            try
            {
                await _concurrencyLock.WaitAsync(stoppingToken);
                try
                {
                    processedAny = await ProcessNextJobAsync(stoppingToken);

                    // Periodic retention cleanup
                    if (_clock.GetUtcNow().UtcDateTime - lastRetentionCheck > retentionCheckInterval)
                    {
                        lastRetentionCheck = _clock.GetUtcNow().UtcDateTime;
                        await RunRetentionCleanupAsync(stoppingToken);
                    }
                }
                finally
                {
                    _concurrencyLock.Release();
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                // Operator logging: log error type only, no content/path/key/token/PII
                _logger.LogWarning("Coach worker loop encountered an error of type {ErrorType}", ex.GetType().Name);
            }

            if (!processedAny)
            {
                try
                {
                    await Task.Delay(1000, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private string GetDataDirectory()
    {
        return _config["Database:DataDirectory"] ?? Path.Combine(_env.ContentRootPath, "App_Data");
    }

    private int GetTimeoutSeconds()
    {
        var configured = _config.GetValue<int?>("Coach:JobTimeoutSeconds") ?? 60;
        return Math.Clamp(configured, 10, 180);
    }

    private int GetMaxRetries()
    {
        var configured = _config.GetValue<int?>("Coach:MaxRetries") ?? 3;
        return Math.Clamp(configured, 1, 10);
    }

    private async Task<bool> ProcessNextJobAsync(CancellationToken stoppingToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var coachService = scope.ServiceProvider.GetRequiredService<CoachService>();

        var nowUtc = _clock.GetUtcNow().UtcDateTime;
        var timeoutSeconds = GetTimeoutSeconds();
        var maxRetries = GetMaxRetries();
        var dataDirectory = GetDataDirectory();

        // 1. Recover expired lease (Finding 6: lease boundary use <= now)
        var expiredJob = await db.CoachJobs
            .Where(j => j.Status == "Processing" && j.LeaseExpiresAtUtc != null && j.LeaseExpiresAtUtc <= nowUtc)
            .OrderBy(j => j.CreatedAtUtc)
            .FirstOrDefaultAsync(stoppingToken);

        if (expiredJob != null)
        {
            if (expiredJob.RetryCount >= maxRetries)
            {
                expiredJob.Status = "Failed";
                expiredJob.ErrorMessage = "Đã vượt quá số lần thử lại tối đa sau sự cố kết nối hoặc máy chủ.";
                expiredJob.CompletedAtUtc = nowUtc;
                expiredJob.LeaseToken = null;
                expiredJob.LeaseExpiresAtUtc = null;
                expiredJob.Version = Guid.NewGuid();

                try
                {
                    await db.SaveChangesAsync(stoppingToken);
                    if (CleanAudioSafe(expiredJob.AudioRelativePath, dataDirectory))
                    {
                        expiredJob.AudioRelativePath = null;
                        await db.SaveChangesAsync(stoppingToken);
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Ignored, another thread handled it
                }
                return true;
            }

            var leaseToken = Guid.NewGuid().ToString("N");
            expiredJob.LeaseToken = leaseToken;
            expiredJob.LeaseExpiresAtUtc = nowUtc.AddSeconds(timeoutSeconds);
            expiredJob.RetryCount++;
            expiredJob.Version = Guid.NewGuid();

            try
            {
                await db.SaveChangesAsync(stoppingToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return true;
            }

            await ExecuteClaimedJobAsync(expiredJob.Id, leaseToken, coachService, dataDirectory, timeoutSeconds, stoppingToken);
            return true;
        }

        // 2. Claim pending job
        var pendingJob = await db.CoachJobs
            .Where(j => j.Status == "Pending")
            .OrderBy(j => j.CreatedAtUtc)
            .FirstOrDefaultAsync(stoppingToken);

        if (pendingJob != null)
        {
            var leaseToken = Guid.NewGuid().ToString("N");
            pendingJob.Status = "Processing";
            pendingJob.LeaseToken = leaseToken;
            pendingJob.LeaseExpiresAtUtc = nowUtc.AddSeconds(timeoutSeconds);
            pendingJob.StartedAtUtc = nowUtc;
            pendingJob.Version = Guid.NewGuid();

            try
            {
                await db.SaveChangesAsync(stoppingToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return true;
            }

            await ExecuteClaimedJobAsync(pendingJob.Id, leaseToken, coachService, dataDirectory, timeoutSeconds, stoppingToken);
            return true;
        }

        return false;
    }

    private async Task ExecuteClaimedJobAsync(
        Guid jobId,
        string leaseToken,
        CoachService coachService,
        string dataDirectory,
        int timeoutSeconds,
        CancellationToken stoppingToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var job = await db.CoachJobs.SingleOrDefaultAsync(j => j.Id == jobId, stoppingToken);
        if (job == null || job.Status != "Processing" || job.LeaseToken != leaseToken)
        {
            return;
        }

        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, timeoutCts.Token);

        CoachResult? evalResult = null;
        string? failureMessage = null;
        bool isFatal = false;
        var audioPathForCleanup = job.AudioRelativePath;

        try
        {
            CoachTopic? topic = job.TopicId.HasValue
                ? await db.CoachTopics.AsNoTracking().SingleOrDefaultAsync(t => t.Id == job.TopicId.Value, stoppingToken)
                : null;

            if (job.Kind == "writing")
            {
                if (string.IsNullOrWhiteSpace(job.InputText))
                {
                    throw new InvalidOperationException("Nội dung bài viết rỗng.");
                }

                var input = new CoachInput
                {
                    Kind = "writing",
                    Exam = job.Exam,
                    Text = job.InputText,
                    TopicId = job.TopicId,
                    TopicTitle = topic?.Title,
                    TopicPrompt = topic?.Prompt,
                    SuggestedOutlineJson = topic?.SuggestedOutlineJson
                };

                evalResult = await coachService.EvaluateAsync(input, linkedCts.Token);
            }
            else // speaking
            {
                if (!string.IsNullOrWhiteSpace(job.AudioRelativePath))
                {
                    var fullAudioPath = CoachQueueService.GetSafeAudioPath(dataDirectory, job.AudioRelativePath);
                    if (fullAudioPath == null || !File.Exists(fullAudioPath))
                    {
                        throw new FileNotFoundException("Tệp âm thanh đã lưu không tìm thấy trên đĩa.");
                    }

                    evalResult = await coachService.AudioFileAsync(
                        fullAudioPath,
                        job.AudioContentType ?? "audio/webm",
                        job.Exam,
                        linkedCts.Token,
                        topic?.Title,
                        topic?.Prompt
                    );
                }
                else if (!string.IsNullOrWhiteSpace(job.InputText))
                {
                    var input = new CoachInput
                    {
                        Kind = "speaking",
                        Exam = job.Exam,
                        Text = job.InputText,
                        TopicId = job.TopicId,
                        TopicTitle = topic?.Title,
                        TopicPrompt = topic?.Prompt,
                        SuggestedOutlineJson = topic?.SuggestedOutlineJson
                    };

                    evalResult = await coachService.EvaluateAsync(input, linkedCts.Token);
                }
                else
                {
                    throw new InvalidOperationException("Không tìm thấy nội dung văn bản hoặc âm thanh của bài nói.");
                }
            }

            // Strict validation check
            var isDemo = coachService.IsDemoMode()
                && (string.IsNullOrWhiteSpace(_config["Ai:LocalOllamaUrl"]) || evalResult.Mode == "mock");
            evalResult = CoachService.ValidateAndSanitizeResult(evalResult, job.Kind == "speaking", isDemo);
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
        {
            failureMessage = "Quá thời gian xử lý đánh giá (timeout 60s). Dịch vụ AI phản hồi chậm.";
        }
        catch (RuleException rex) when (AllowedRuleMessages.Contains(rex.Message))
        {
            failureMessage = rex.Message;
            isFatal = true;
        }
        catch (HttpRequestException)
        {
            failureMessage = "Dịch vụ AI phản hồi không hợp lệ hoặc gián đoạn. Không có kết quả trực tiếp nào được ghi nhận.";
        }
        catch (InvalidOperationException iex) when (iex.Message.Contains("Chưa được cấu hình", StringComparison.OrdinalIgnoreCase))
        {
            // Finding 6: Missing AI config is fatal immediately, no indefinitely pending
            failureMessage = "Dịch vụ AI chưa được cấu hình. Hệ thống không tạo kết quả giả định.";
            isFatal = true;
        }
        catch (Exception)
        {
            // Finding 2: Safe generic user error without exposing raw exception details/tokens
            failureMessage = "Đánh giá không thành công do sự cố dịch vụ hoặc lỗi cấu trúc dữ liệu phản hồi.";
        }

        var completionTime = _clock.GetUtcNow().UtcDateTime;

        if (evalResult != null)
        {
            job.Status = "Succeeded";
            job.ResultJson = JsonSerializer.Serialize(evalResult);
            job.CompletedAtUtc = completionTime;
            job.LeaseToken = null;
            job.LeaseExpiresAtUtc = null;
            job.ErrorMessage = null;
            job.Version = Guid.NewGuid();

            // Minimal audit record: strictly minimal, NEVER log content/keys/transcripts
            var auditLog = new AiEvaluationLog
            {
                UserId = job.UserId,
                Kind = job.Kind,
                Mode = evalResult.Mode,
                Cefr = evalResult.Cefr ?? "Mock",
                CreatedAt = completionTime
            };
            db.AiLogs.Add(auditLog);

            try
            {
                // Finding 4: Persist terminal state FIRST before deleting audio
                await db.SaveChangesAsync(stoppingToken);

                // Delete audio only AFTER successful commit
                if (!string.IsNullOrWhiteSpace(audioPathForCleanup))
                {
                    if (CleanAudioSafe(audioPathForCleanup, dataDirectory))
                    {
                        job.AudioRelativePath = null;
                        await db.SaveChangesAsync(stoppingToken);
                    }
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                _logger.LogWarning("Concurrency conflict while saving coach job {JobId}", jobId);
            }
        }
        else
        {
            var maxRetries = GetMaxRetries();
            if (!isFatal && job.RetryCount + 1 < maxRetries && !timeoutCts.IsCancellationRequested)
            {
                // Transient error: retry! KEEP audio file!
                job.Status = "Pending";
                job.LeaseToken = null;
                job.LeaseExpiresAtUtc = null;
                job.RetryCount++;
                job.Version = Guid.NewGuid();

                try
                {
                    await db.SaveChangesAsync(stoppingToken);
                }
                catch (DbUpdateConcurrencyException)
                {
                    _logger.LogWarning("Concurrency conflict while saving retry for coach job {JobId}", jobId);
                }
            }
            else
            {
                // Terminal failure: persist state first
                job.Status = "Failed";
                job.ErrorMessage = failureMessage ?? "Không thể hoàn tất đánh giá.";
                job.CompletedAtUtc = completionTime;
                job.LeaseToken = null;
                job.LeaseExpiresAtUtc = null;
                job.Version = Guid.NewGuid();

                try
                {
                    await db.SaveChangesAsync(stoppingToken);

                    // Delete audio only AFTER successful commit
                    if (!string.IsNullOrWhiteSpace(audioPathForCleanup))
                    {
                        if (CleanAudioSafe(audioPathForCleanup, dataDirectory))
                        {
                            job.AudioRelativePath = null;
                            await db.SaveChangesAsync(stoppingToken);
                        }
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    _logger.LogWarning("Concurrency conflict while saving failed state for coach job {JobId}", jobId);
                }
            }
        }
    }

    private static bool CleanAudioSafe(string? relativePath, string dataDirectory)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return true;

        var fullPath = CoachQueueService.GetSafeAudioPath(dataDirectory, relativePath);
        if (fullPath == null) return false;
        if (File.Exists(fullPath))
        {
            try
            {
                File.Delete(fullPath);
            }
            catch
            {
                return false;
            }
        }
        return !File.Exists(fullPath);
    }

    private async Task RunRetentionCleanupAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var queue = scope.ServiceProvider.GetRequiredService<CoachQueueService>();
            await queue.PruneExpiredContentAsync(GetDataDirectory(), stoppingToken);
        }
        catch (Exception ex)
        {
            // Operator logging: log error type only, no paths/PII
            _logger.LogWarning("Retention cleanup encountered an error of type {ErrorType}", ex.GetType().Name);
        }
    }
}
