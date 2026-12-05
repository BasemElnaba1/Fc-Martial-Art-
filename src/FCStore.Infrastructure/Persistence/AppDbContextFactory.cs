using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FCStore.Infrastructure.Persistence;

public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var databaseProvider = Environment.GetEnvironmentVariable("DatabaseProvider") ?? "Sqlite";
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var sqliteConn =
                Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? "Data Source=../../.localdata/fcstore.db";

            var sqliteBuilder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(sqliteConn);
            if (!string.IsNullOrWhiteSpace(sqliteBuilder.DataSource)
                && !string.Equals(sqliteBuilder.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
            {
                var fullPath = Path.GetFullPath(sqliteBuilder.DataSource);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                sqliteBuilder.DataSource = fullPath;
                sqliteConn = sqliteBuilder.ToString();
            }

            optionsBuilder.UseSqlite(sqliteConn, sqlite =>
                sqlite.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
        }
        else
        {
            var sqlServerConn =
                Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
                ?? "Server=localhost,1433;Database=FCStoreDb;User Id=sa;Password=Your_password123;TrustServerCertificate=True;MultipleActiveResultSets=true";

            optionsBuilder.UseSqlServer(sqlServerConn, sql =>
                sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
        }

        return new AppDbContext(optionsBuilder.Options);
    }
}
