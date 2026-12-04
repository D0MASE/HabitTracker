using Npgsql;

namespace HabitTracker.Persistence;

/// <summary>
/// Hosting providers (e.g. Render) give the database address as a URL:
/// postgresql://user:password@host:5432/database. Npgsql expects "Host=...;Username=...".
/// This converts the URL form; any other value is returned unchanged.
/// </summary>
public static class ConnectionStringParser
{
    public static string Normalize(string connectionString)
    {
        if (!connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return connectionString;
        }

        Uri uri = new Uri(connectionString);
        string[] credentials = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(credentials[0]),
            Password = credentials.Length > 1 ? Uri.UnescapeDataString(credentials[1]) : null,
            // Use TLS when the server supports it (required for external connections to managed databases).
            SslMode = SslMode.Prefer
        };

        return builder.ConnectionString;
    }
}
