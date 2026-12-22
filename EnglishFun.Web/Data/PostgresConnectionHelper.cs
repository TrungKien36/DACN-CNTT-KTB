using Npgsql;

namespace EnglishFun.Web.Data;

/// <summary>
/// Chuẩn hóa chuỗi kết nối PostgreSQL dạng URI (postgresql://... từ Neon / Render)
/// sang định dạng key-value chuẩn của NpgsqlConnectionStringBuilder.
/// </summary>
public static class PostgresConnectionHelper
{
    public static string NormalizeConnectionString(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new ArgumentException("Chuỗi kết nối PostgreSQL không được để trống.", nameof(raw));
        }

        var trimmed = raw.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        var uri = new Uri(trimmed);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'))
        };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var userParts = uri.UserInfo.Split(':', 2);
            builder.Username = Uri.UnescapeDataString(userParts[0]);
            if (userParts.Length == 2)
            {
                builder.Password = Uri.UnescapeDataString(userParts[1]);
            }
        }

        var sslModeSet = false;
        var query = uri.Query.TrimStart('?');
        if (!string.IsNullOrEmpty(query))
        {
            foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=', 2);
                if (kv.Length != 2) continue;

                var key = Uri.UnescapeDataString(kv[0]).Trim().ToLowerInvariant();
                var value = Uri.UnescapeDataString(kv[1]).Trim().ToLowerInvariant();

                if (key == "sslmode")
                {
                    builder.SslMode = value switch
                    {
                        "disable" => SslMode.Disable,
                        "allow" => SslMode.Allow,
                        "prefer" => SslMode.Prefer,
                        "verify-ca" => SslMode.VerifyCA,
                        "verify-full" => SslMode.VerifyFull,
                        _ => SslMode.Require
                    };
                    sslModeSet = true;
                }
                // Bỏ qua các tham số mở rộng như channel_binding để tránh lỗi parser
            }
        }

        if (!sslModeSet)
        {
            builder.SslMode = SslMode.Require;
        }

        return builder.ConnectionString;
    }
}
