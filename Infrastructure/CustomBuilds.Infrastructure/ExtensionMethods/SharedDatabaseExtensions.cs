using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CustomBuilds.Infrastructure.ExtensionMethods;

public static class SharedDatabaseExtensions
{
    public static void UseStoreDatabase(
        this DbContextOptionsBuilder options,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Application");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Configure ConnectionStrings:Application with a SQL Server connection string.");
        }

        options.UseSqlServer(connectionString);
    }
}
