using Microsoft.Extensions.Hosting;

namespace EnglishFun.Web.Services;

public static class UrlSecurityHelper
{
    public static string GetTrustedPublicOrigin(IConfiguration config, IHostEnvironment env)
    {
        var configured = config["App:PublicOrigin"] ?? config["PublicOrigin"];
        if (!string.IsNullOrWhiteSpace(configured) && Uri.TryCreate(configured, UriKind.Absolute, out var uri))
        {
            // Validate: no user credentials in origin
            if (!string.IsNullOrEmpty(uri.UserInfo))
            {
                throw new InvalidOperationException("Configured public origin must not contain user credentials.");
            }

            if (uri.Scheme == Uri.UriSchemeHttps || (env.IsDevelopment() && uri.Scheme == Uri.UriSchemeHttp))
            {
                return uri.GetLeftPart(UriPartial.Authority);
            }

            if (!env.IsDevelopment() && uri.Scheme != Uri.UriSchemeHttps)
            {
                throw new InvalidOperationException("Production public origin must use HTTPS scheme.");
            }
        }

        if (env.IsDevelopment())
        {
            // Default trusted development origin matching approved preview host:port
            return "http://127.0.0.1:5080";
        }

        throw new InvalidOperationException("App:PublicOrigin must be configured as a valid HTTPS origin in production.");
    }
}
