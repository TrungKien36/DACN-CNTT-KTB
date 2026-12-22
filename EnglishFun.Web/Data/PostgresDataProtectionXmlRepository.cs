using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Npgsql;

namespace EnglishFun.Web.Data;

/// <summary>
/// Lưu khóa ASP.NET Core DataProtection bền vững trong PostgreSQL (Neon)
/// để cookie đăng nhập và mã chống CSRF không bị vô hiệu hóa khi Render khởi động lại container.
/// </summary>
public sealed class PostgresDataProtectionXmlRepository(string connectionString) : IXmlRepository
{
    private const string EnsureTableSql = """
        CREATE TABLE IF NOT EXISTS "DataProtectionKeys" (
            "Id" SERIAL PRIMARY KEY,
            "FriendlyName" TEXT NULL,
            "Xml" TEXT NOT NULL
        );
        """;

    public IReadOnlyCollection<XElement> GetAllElements()
    {
        var result = new List<XElement>();
        using var conn = new NpgsqlConnection(connectionString);
        conn.Open();
        using (var ensureCmd = new NpgsqlCommand(EnsureTableSql, conn))
        {
            ensureCmd.ExecuteNonQuery();
        }
        using var selectCmd = new NpgsqlCommand("""SELECT "Xml" FROM "DataProtectionKeys" ORDER BY "Id";""", conn);
        using var reader = selectCmd.ExecuteReader();
        while (reader.Read())
        {
            var xml = reader.GetString(0);
            if (!string.IsNullOrWhiteSpace(xml))
            {
                result.Add(XElement.Parse(xml));
            }
        }
        return result.AsReadOnly();
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        using var conn = new NpgsqlConnection(connectionString);
        conn.Open();
        using (var ensureCmd = new NpgsqlCommand(EnsureTableSql, conn))
        {
            ensureCmd.ExecuteNonQuery();
        }
        using var insertCmd = new NpgsqlCommand(
            """INSERT INTO "DataProtectionKeys" ("FriendlyName", "Xml") VALUES (@name, @xml);""",
            conn);
        insertCmd.Parameters.AddWithValue("name", (object?)friendlyName ?? DBNull.Value);
        insertCmd.Parameters.AddWithValue("xml", element.ToString(SaveOptions.DisableFormatting));
        insertCmd.ExecuteNonQuery();
    }
}
