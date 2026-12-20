using Serilog;
using Serilog.Events;
using Serilog.Sinks.MSSqlServer;

namespace Site_Api_V2.Infrastructure.Logging;

/// <summary>Configures Serilog console, rolling file, and SQL Server dbo.Logs sinks.</summary>
internal static class SerilogExtensions
{
    public static void ConfigureSiteSerilog(this ConfigureHostBuilder host)
    {
        host.UseSerilog((context, services, loggerConfiguration) =>
        {
            loggerConfiguration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(
                    path: "logs/site-api-v2-.log",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14);

            var connectionString = context.Configuration.GetConnectionString("DefaultConnection");
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                loggerConfiguration.WriteTo.MSSqlServer(
                    connectionString: connectionString,
                    sinkOptions: new MSSqlServerSinkOptions
                    {
                        TableName = "Logs",
                        SchemaName = "dbo",
                        AutoCreateSqlDatabase = false,
                        AutoCreateSqlTable = false,
                        BatchPostingLimit = 100,
                        BatchPeriod = TimeSpan.FromSeconds(5)
                    });
            }
        }, preserveStaticLogger: true);
    }
}
