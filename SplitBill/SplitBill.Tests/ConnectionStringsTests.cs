using Npgsql;
using SplitBill.Data;

namespace SplitBill.Tests;

public class ConnectionStringsTests
{
    [Fact]
    public void NeonUrl_IsConverted()
    {
        string result = ConnectionStrings.ToNpgsql(
            "postgresql://ivan:p%40ss@ep-test.neon.tech/splitbill?sslmode=require&channel_binding=require");

        var builder = new NpgsqlConnectionStringBuilder(result);
        Assert.Equal("ep-test.neon.tech", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("splitbill", builder.Database);
        Assert.Equal("ivan", builder.Username);
        Assert.Equal("p@ss", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void UsualString_IsNotChanged()
    {
        const string value = "Host=localhost;Database=splitbill;Username=postgres;Password=123";

        Assert.Equal(value, ConnectionStrings.ToNpgsql(value));
    }
}
