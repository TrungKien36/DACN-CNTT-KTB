namespace EnglishFun.Web.Services;

public record EmailDispatchResult(bool Success, string? ErrorMessage = null, bool IsSimulated = false);

public interface IAuthMailService
{
    Task<EmailDispatchResult> SendPasswordResetEmailAsync(string toEmail, string resetUrl);
}
