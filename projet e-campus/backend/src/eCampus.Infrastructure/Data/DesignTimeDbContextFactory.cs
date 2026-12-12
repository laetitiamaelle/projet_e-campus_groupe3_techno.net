using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace eCampus.Infrastructure.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var basePath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "eCampus.Web"));
        if (!Directory.Exists(basePath))
            basePath = Directory.GetCurrentDirectory();

        var config = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var provider = config["Database:Provider"] ?? "Sqlite";
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        if (provider.Equals("MySql", StringComparison.OrdinalIgnoreCase))
        {
            var cs = config.GetConnectionString("MySqlConnection")
                ?? "Server=127.0.0.1;Port=3306;Database=ecampus_db;User=ecampus_user;Password=EcampusPassword123!;";
            optionsBuilder.UseMySql(cs, ServerVersion.AutoDetect(cs));
        }
        else
        {
            var cs = config.GetConnectionString("DefaultConnection") ?? "Data Source=ecampus.db";
            optionsBuilder.UseSqlite(cs);
        }

        return new AppDbContext(optionsBuilder.Options);
    }
}
