using EnglishFun.Web.Data;
using Npgsql;

namespace EnglishFun.Tests;

public class PostgresConnectionHelperTests
{
    [Fact]
    public void NormalizesNeonPostgresUri()
    {
        const string uri = "postgresql://neondb_owner:p%40ss%231@ep-cool-123.us-east-2.aws.neon.tech/neondb?sslmode=require&channel_binding=require";

        var normalized = PostgresConnectionHelper.NormalizeConnectionString(uri);
        var builder = new NpgsqlConnectionStringBuilder(normalized);

        Assert.Equal("ep-cool-123.us-east-2.aws.neon.tech", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("neondb", builder.Database);
        Assert.Equal("neondb_owner", builder.Username);
        Assert.Equal("p@ss#1", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void PassesStandardKeyValueConnectionStringThrough()
    {
        const string raw = "Host=localhost;Database=ef;Username=u;Password=p";

        var normalized = PostgresConnectionHelper.NormalizeConnectionString(raw);

        Assert.Equal(raw, normalized);
    }
}
