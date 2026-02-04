using PCF.API.Data;
using Npgsql;
using Microsoft.EntityFrameworkCore;

namespace PCF.API.Extensions;

public static class DatabaseExtensions
{
    public static void AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        
        // Log connection string for debugging (mask password)
        // var maskedConnectionString = connectionString?.Replace(GetPasswordFromConnectionString(connectionString), "***");
        // TEMPORARY DEBUGGING: The following line logs the full connection string.
        Console.WriteLine($"Database Connection String: {connectionString}");
        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionString);
        dataSourceBuilder.EnableDynamicJson(); 
        var dataSource = dataSourceBuilder.Build();
        
        services.AddDbContext<PCFDbContext>(options =>
        {
            //options.UseNpgsql(connectionString);
            options.UseNpgsql(dataSource);

            // Enable sensitive data logging in development
            if (Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development")
            {
                options.EnableSensitiveDataLogging();
                options.EnableDetailedErrors();
                options.LogTo(Console.WriteLine, LogLevel.Information);
            }
        });
    }
    
    private static string GetPasswordFromConnectionString(string? connectionString)
    {
        if (string.IsNullOrEmpty(connectionString)) return "";
        
        var parts = connectionString.Split(';');
        var passwordPart = parts.FirstOrDefault(p => p.Trim().StartsWith("Password=", StringComparison.OrdinalIgnoreCase));
        
        return passwordPart?.Split('=')[1] ?? "";
    }
    
    public static async Task MigrateDatabase(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PCFDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        
        try
        {
            // Apply pending migrations
            await context.Database.MigrateAsync();
            logger.LogInformation("Database migration completed successfully");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Database migration failed. Application will continue without database connection.");
            // Don't throw - allow application to start even if database is not available
            // Health check endpoint will report the database status
        }
    }
}