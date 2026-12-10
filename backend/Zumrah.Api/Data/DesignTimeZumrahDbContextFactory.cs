using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using MySql.Data.MySqlClient;

namespace Zumrah.Api.Data;

public sealed class DesignTimeZumrahDbContextFactory : IDesignTimeDbContextFactory<ZumrahDbContext>
{
    public ZumrahDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__LocalConnection") ??
            "Server=127.0.0.1;Port=3307;Database=zumrah_multi_design;User ID=zumrah_design;";
        return new ZumrahDbContext(new DbContextOptionsBuilder<ZumrahDbContext>()
            .UseMySQL(LocalConnection.RequireLoopback(connection)).Options);
    }
}

internal static class LocalConnection
{
    public static string RequireLoopback(string connection)
    {
        var settings = new MySqlConnectionStringBuilder(connection);
        if (settings.Server is not ("127.0.0.1" or "localhost" or "::1") ||
            string.IsNullOrWhiteSpace(settings.Database) || settings.UserID.Equals("root", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Use a named local database and an unprivileged account.");

        return settings.ConnectionString;
    }
}
