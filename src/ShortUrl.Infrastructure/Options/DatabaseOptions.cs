namespace ShortUrl.Infrastructure.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>
    /// Database provider. Accepted values: SqlServer, MySql, PostgreSql, Sqlite.
    /// When empty or absent the application falls back to in-memory storage.
    /// </summary>
    public string Provider { get; set; } = string.Empty;

    /// <summary>
    /// ADO.NET connection string for the selected provider.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;
}
