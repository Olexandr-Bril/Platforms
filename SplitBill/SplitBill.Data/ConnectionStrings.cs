using Npgsql;

namespace SplitBill.Data;

public static class ConnectionStrings
{
    // Neon дає адресу у вигляді postgresql://user:pass@host/db, а Npgsql такий формат не розуміє
    public static string ToNpgsql(string value)
    {
        value = value.Trim();

        if (!value.StartsWith("postgres://") && !value.StartsWith("postgresql://"))
        {
            return value;
        }

        var uri = new Uri(value);
        string[] user = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.Trim('/'),
            Username = Uri.UnescapeDataString(user[0]),
            Password = user.Length > 1 ? Uri.UnescapeDataString(user[1]) : null,
            SslMode = SslMode.Require,
        };

        return builder.ConnectionString;
    }
}
