using EnglishFun.Web.Data;
using EnglishFun.Web.Models;
using EnglishFun.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EnglishFun.Web.Controllers;

[Authorize]
public class CoachController : Controller
{
    private readonly CoachService _coach;
    private readonly CoachQueueService _queue;
    private readonly AppDbContext _db;
    private readonly CurrentUser _current;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;

    public CoachController(
        CoachService coach,
        CoachQueueService queue,
        AppDbContext db,
        CurrentUser current,
        IConfiguration config,
        IWebHostEnvironment env)
    {
        _coach = coach;
        _queue = queue;
        _db = db;
        _current = current;
        _config = config;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string kind = "writing", CancellationToken token = default)
    {
        var inputKind = kind == "speaking" ? "speaking" : "writing";
        var dailyLimit = _queue.GetDailyQuotaLimit();
        var dailyUsed = await _queue.GetDailyQuotaUsedAsync(_current.Id, token);
        var topics = await _queue.GetActiveTopicsAsync(inputKind, token);

        // Render fresh protected user-bound nonce token
        var nonceToken = _queue.CreateProtectedNonceToken(_current.Id);

        var model = new CoachPageModel(
            Input: new CoachInput
            {
                Kind = inputKind,
                Nonce = nonceToken
            },
            DailyQuotaLimit: dailyLimit,
            DailyQuotaUsed: dailyUsed,
            Topics: topics
        );

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("coach")]
    public async Task<IActionResult> Index(CoachInput input, CancellationToken token)
    {
        input.Kind = input.Kind == "speaking" ? "speaking" : "writing";

        var dailyLimit = _queue.GetDailyQuotaLimit();
        var dailyUsed = await _queue.GetDailyQuotaUsedAsync(_current.Id, token);
        var topics = await _queue.GetActiveTopicsAsync(input.Kind, token);

        if (!ModelState.IsValid)
        {
            input.Nonce ??= _queue.CreateProtectedNonceToken(_current.Id);
            return View(new CoachPageModel(input, DailyQuotaLimit: dailyLimit, DailyQuotaUsed: dailyUsed, Topics: topics));
        }

        string rawNonce;
        try
        {
            // Validate protected user-bound nonce token (Finding 3)
            rawNonce = _queue.ValidateAndExtractNonce(_current.Id, input.Nonce);
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError("", ex.Message);
            input.Nonce = _queue.CreateProtectedNonceToken(_current.Id);
            return View(new CoachPageModel(input, DailyQuotaLimit: dailyLimit, DailyQuotaUsed: dailyUsed, Topics: topics));
        }

        try
        {
            var job = await _queue.SubmitTextJobAsync(_current.Id, rawNonce, input.Kind, input.Exam, input.Text, token, input.TopicId);

            var isAjax = Request.Headers.XRequestedWith == "XMLHttpRequest"
                || Request.Headers.Accept.ToString().Contains("application/json");

            if (isAjax)
            {
                var freshToken = _queue.CreateProtectedNonceToken(_current.Id);
                return Json(new { jobId = job.Id, status = job.Status, nonce = freshToken });
            }

            return RedirectToAction(nameof(Job), new { id = job.Id });
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            ModelState.AddModelError("", ex.Message);
            input.Nonce = _queue.CreateProtectedNonceToken(_current.Id);
            return View(new CoachPageModel(input, DailyQuotaLimit: dailyLimit, DailyQuotaUsed: dailyUsed, Topics: topics));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("coach")]
    [RequestSizeLimit(11 * 1024 * 1024)]
    public async Task<IActionResult> Audio(
        IFormFile? audio,
        string exam = "general",
        string? nonce = null,
        Guid? topicId = null,
        string? transcript = null,
        CancellationToken token = default)
    {
        var validExams = new[] { "general", "ielts", "toeic" };
        if (audio == null || !validExams.Contains(exam))
        {
            return BadRequest(new { error = "Tệp hoặc loại bài thi không hợp lệ." });
        }

        string rawNonce;
        try
        {
            // Validate protected user-bound nonce token (Finding 3)
            rawNonce = _queue.ValidateAndExtractNonce(_current.Id, nonce);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        var dataDirectory = _config["Database:DataDirectory"] ?? Path.Combine(_env.ContentRootPath, "App_Data");

        try
        {
            CoachJob job;
            var cleanedTranscript = (transcript ?? "").Trim();
            if (cleanedTranscript.Length >= 10)
            {
                job = await _queue.SubmitTextJobAsync(_current.Id, rawNonce, "speaking", exam, cleanedTranscript, token, topicId);
            }
            else
            {
                job = await _queue.SubmitAudioJobAsync(_current.Id, rawNonce, exam, audio, dataDirectory, token, topicId);
            }

            var freshToken = _queue.CreateProtectedNonceToken(_current.Id);
            return Json(new { jobId = job.Id, status = job.Status, nonce = freshToken });
        }
        catch (RuleException e)
        {
            return BadRequest(new { error = e.Message });
        }
        catch (ArgumentException e)
        {
            return BadRequest(new { error = e.Message });
        }
        catch (InvalidOperationException e)
        {
            return BadRequest(new { error = e.Message });
        }
        catch (Exception)
        {
            return StatusCode(503, new
            {
                error = "Không thể tiếp nhận tệp âm thanh lúc này. Hãy thử lại sau."
            });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Job(Guid id, CancellationToken token = default)
    {
        var model = await _queue.GetJobViewModelForOwnerAsync(id, _current.Id, token);
        if (model == null)
        {
            return NotFound();
        }

        if (!model.IsOwner)
        {
            return Forbid();
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Status(Guid id, CancellationToken token = default)
    {
        var model = await _queue.GetJobViewModelForOwnerAsync(id, _current.Id, token);
        if (model == null)
        {
            return NotFound(new { error = "Không tìm thấy yêu cầu đánh giá." });
        }

        if (!model.IsOwner)
        {
            return Forbid();
        }

        return Json(new
        {
            id = model.Id,
            status = model.Status,
            errorMessage = model.ErrorMessage,
            result = model.Result,
            completedAt = model.CompletedAtUtc
        });
    }

    [HttpGet]
    public async Task<IActionResult> History(int page = 1, CancellationToken token = default)
    {
        var model = await _queue.GetPagedHistoryForOwnerAsync(_current.Id, page, 10, token);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetQuota(string kind = "writing", CancellationToken token = default)
    {
        if (!_env.IsDevelopment())
        {
            return NotFound();
        }

        await _queue.ResetDailyQuotaAsync(_current.Id, token);
        TempData["Success"] = "Đã làm mới hạn mức luyện tập Coach hôm nay.";
        return RedirectToAction(nameof(Index), new { kind = kind == "speaking" ? "speaking" : "writing" });
    }
}
