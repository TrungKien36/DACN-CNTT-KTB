using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EnglishFun.Web.Services;

public class AuthMailService : IAuthMailService
{
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _env;
    private readonly ILogger<AuthMailService> _logger;
    private readonly Func<MailMessage, CancellationToken, Task>? _smtpTransport;
    private readonly IHttpClientFactory? _httpClientFactory;

    [ActivatorUtilitiesConstructor]
    public AuthMailService(
        IConfiguration config,
        IHostEnvironment env,
        ILogger<AuthMailService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _config = config;
        _env = env;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    public AuthMailService(
        IConfiguration config,
        IHostEnvironment env,
        ILogger<AuthMailService> logger)
        : this(config, env, logger, (Func<MailMessage, CancellationToken, Task>?)null)
    {
    }

    public AuthMailService(
        IConfiguration config,
        IHostEnvironment env,
        ILogger<AuthMailService> logger,
        Func<MailMessage, CancellationToken, Task>? smtpTransport)
    {
        _config = config;
        _env = env;
        _logger = logger;
        _smtpTransport = smtpTransport;
    }

    public async Task<EmailDispatchResult> SendPasswordResetEmailAsync(string toEmail, string resetUrl)
    {
        var dataDirectory = _config["Database:DataDirectory"] ?? Path.Combine(_env.ContentRootPath, "App_Data");
        var host = _config["Smtp:Host"];
        var port = _config.GetValue<int?>("Smtp:Port") ?? 587;
        var user = _config["Smtp:Username"];
        var pass = _config["Smtp:Password"];
        var configuredFrom = _config["Smtp:From"];
        var from = !string.IsNullOrWhiteSpace(configuredFrom)
            ? configuredFrom
            : (!string.IsNullOrWhiteSpace(user) ? user : "noreply@englishfun.local");
        var enableSsl = _config.GetValue<bool?>("Smtp:EnableSsl") ?? true;
        var usePreview = _config.GetValue<bool>("Smtp:UsePreview", false);
        var timeoutMs = Math.Clamp(_config.GetValue<int?>("Smtp:TimeoutMs") ?? 10000, 100, 30000);
        var webhookUrl = _config["Email:WebhookUrl"]?.Trim();
        var webhookSecret = _config["Email:WebhookSecret"]?.Trim() ?? "";

        var isSmtpConfigured = !string.IsNullOrWhiteSpace(host) &&
                               !string.IsNullOrWhiteSpace(user) &&
                               !string.IsNullOrWhiteSpace(pass);
        var isWebhookConfigured = !string.IsNullOrWhiteSpace(webhookUrl);

        // Chế độ Development chưa cấu hình Webhook/SMTP thật (hoặc bật Smtp:UsePreview=true):
        // Lưu file JSON xem trước trong App_Data/mail-previews thay vì gửi mail ra ngoài.
        if (_env.IsDevelopment() && (usePreview || (!isWebhookConfigured && !isSmtpConfigured)))
        {
            try
            {
                var previewDir = Path.Combine(dataDirectory, "mail-previews");
                Directory.CreateDirectory(previewDir);

                var previewData = new
                {
                    Id = Guid.NewGuid(),
                    To = toEmail,
                    From = from,
                    Subject = "EnglishFun - Yêu cầu đặt lại mật khẩu",
                    ResetUrl = resetUrl,
                    CreatedAt = DateTime.UtcNow,
                    Body = $"Xin chào,\n\nBạn (hoặc ai đó) vừa yêu cầu đặt lại mật khẩu cho tài khoản EnglishFun.\nVui lòng truy cập liên kết sau trong vòng 30 phút để thiết lập mật khẩu mới:\n{resetUrl}\n\nNếu bạn không yêu cầu điều này, xin vui lòng bỏ qua thư này."
                };

                var filePath = Path.Combine(previewDir, $"mail-{previewData.CreatedAt:yyyyMMddHHmmss}-{previewData.Id:N}.json");
                await File.WriteAllTextAsync(filePath, JsonSerializer.Serialize(previewData, new JsonSerializerOptions { WriteIndented = true }));

                return new EmailDispatchResult(Success: true, IsSimulated: true);
            }
            catch (Exception)
            {
                _logger.LogError("Failed to write development mail preview.");
                return new EmailDispatchResult(Success: false, ErrorMessage: "Failed to persist mail preview in development.");
            }
        }

        var encodedUrl = WebUtility.HtmlEncode(resetUrl);
        var subject = "EnglishFun - Yêu cầu đặt lại mật khẩu";
        var htmlBody = $"""
            <div style="font-family: 'Segoe UI', Arial, sans-serif; max-width: 560px; margin: 0 auto; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; background: #ffffff;">
                <div style="background: #1d4ed8; color: #ffffff; padding: 20px 24px;">
                    <h2 style="margin: 0; font-size: 20px;">EnglishFun · Khôi phục mật khẩu</h2>
                </div>
                <div style="padding: 24px; color: #1e293b; line-height: 1.6;">
                    <p>Xin chào,</p>
                    <p>Chúng tôi nhận được yêu cầu đặt lại mật khẩu cho tài khoản <strong>EnglishFun</strong> gắn với email này.</p>
                    <p style="text-align: center; margin: 28px 0;">
                        <a href="{encodedUrl}" style="display: inline-block; background: #2563eb; color: #ffffff; text-decoration: none; font-weight: 600; padding: 12px 24px; border-radius: 8px;">
                            Đặt lại mật khẩu ngay
                        </a>
                    </p>
                    <p style="font-size: 13px; color: #475569;">
                        Liên kết chỉ có hiệu lực trong vòng <strong>30 phút</strong> và chỉ sử dụng được <strong>một lần duy nhất</strong>.<br />
                        Nếu nút bấm không hoạt động, hãy sao chép đường dẫn sau dán vào trình duyệt:<br />
                        <a href="{encodedUrl}" style="color: #2563eb; word-break: break-all;">{encodedUrl}</a>
                    </p>
                    <hr style="border: none; border-top: 1px solid #e2e8f0; margin: 20px 0;" />
                    <p style="font-size: 12px; color: #64748b; margin: 0;">
                        Nếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua email này. Tài khoản của bạn vẫn được bảo vệ an toàn.
                    </p>
                </div>
            </div>
            """;

        // Ưu tiên gửi qua HTTPS Email Webhook (cổng 443 — VD: Google Apps Script) để hoạt động trên Render Free (chặn SMTP 25/465/587)
        if (isWebhookConfigured)
        {
            if (!Uri.TryCreate(webhookUrl, UriKind.Absolute, out var webhookUri) ||
                (webhookUri.Scheme != Uri.UriSchemeHttps && !(_env.IsDevelopment() && webhookUri.IsLoopback)))
            {
                _logger.LogError("Email webhook URL is invalid or does not use HTTPS.");
                return new EmailDispatchResult(Success: false, ErrorMessage: "Email webhook URL must use HTTPS.");
            }

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(Math.Max(timeoutMs, 15000)));
                using var client = _httpClientFactory?.CreateClient("EmailWebhook") ?? new HttpClient();
                using var res = await client.PostAsJsonAsync(webhookUri, new
                {
                    secret = webhookSecret,
                    to = toEmail,
                    subject,
                    html = htmlBody,
                    fromName = "EnglishFun"
                }, cts.Token);

                if (!res.IsSuccessStatusCode)
                {
                    _logger.LogError("Email webhook delivery returned HTTP {StatusCode}.", (int)res.StatusCode);
                    return new EmailDispatchResult(Success: false, ErrorMessage: "Email webhook rejected delivery.");
                }

                var bodyText = await res.Content.ReadAsStringAsync(cts.Token);
                if (!string.IsNullOrWhiteSpace(bodyText) && bodyText.TrimStart().StartsWith('{'))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(bodyText);
                        if (doc.RootElement.TryGetProperty("ok", out var okProp) && okProp.ValueKind == JsonValueKind.False)
                        {
                            _logger.LogError("Email webhook reported delivery failure.");
                            return new EmailDispatchResult(Success: false, ErrorMessage: "Email webhook reported failure.");
                        }
                    }
                    catch (JsonException)
                    {
                        // Non-JSON response with 2xx is accepted
                    }
                }

                return new EmailDispatchResult(Success: true);
            }
            catch (OperationCanceledException)
            {
                _logger.LogError("Email webhook delivery timed out.");
                return new EmailDispatchResult(Success: false, ErrorMessage: "Email webhook dispatch timed out.");
            }
            catch (Exception)
            {
                _logger.LogError("Email webhook delivery failed due to network error.");
                return new EmailDispatchResult(Success: false, ErrorMessage: "Email webhook dispatch failed.");
            }
        }

        // Môi trường Production bắt buộc phải cấu hình đầy đủ Webhook HTTPS hoặc SMTP
        if (!isSmtpConfigured)
        {
            _logger.LogError("SMTP service is not configured in production environment. Outbound email dispatch is disabled.");
            return new EmailDispatchResult(Success: false, ErrorMessage: "SMTP service is unconfigured.");
        }

        // Gửi email thật qua Gmail SMTP (STARTTLS cổng 587) — gửi đúng 1 lần, không retry mù
        try
        {
            using var message = new MailMessage
            {
                From = new MailAddress(from, "EnglishFun"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true,
                BodyEncoding = System.Text.Encoding.UTF8,
                SubjectEncoding = System.Text.Encoding.UTF8
            };
            message.To.Add(toEmail);

            using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(timeoutMs));
            if (_smtpTransport != null)
            {
                await _smtpTransport(message, cts.Token);
            }
            else
            {
                using var client = new SmtpClient(host, port)
                {
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(user, pass),
                    EnableSsl = enableSsl,
                    Timeout = timeoutMs
                };
                await client.SendMailAsync(message, cts.Token);
            }

            return new EmailDispatchResult(Success: true);
        }
        catch (OperationCanceledException)
        {
            _logger.LogError("SMTP outbound delivery timed out.");
            return new EmailDispatchResult(Success: false, ErrorMessage: "SMTP outbound dispatch timed out.");
        }
        catch (Exception)
        {
            // Fail closed: log generic operator error without token or sensitive user PII
            _logger.LogError("SMTP outbound delivery failed due to network or authentication rejection.");
            return new EmailDispatchResult(Success: false, ErrorMessage: "SMTP outbound dispatch failed.");
        }
    }
}
