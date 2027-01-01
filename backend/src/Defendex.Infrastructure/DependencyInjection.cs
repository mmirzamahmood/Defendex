using Defendex.Application;
using Defendex.Infrastructure.Identity;
using Defendex.Infrastructure.Persistence;
using Defendex.Infrastructure.Services;
using Defendex.Infrastructure.Wazuh;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Defendex.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddDefendexInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "Sqlite";
        var connectionString = configuration.GetConnectionString("Default");

        services.AddDbContext<DefendexDbContext>(options =>
        {
            if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException(
                        "ConnectionStrings:Default is required when Database:Provider is SqlServer. " +
                        "Provide it via environment variables or user-secrets, never in source control.");
                }

                options.UseSqlServer(connectionString);
            }
            else
            {
                options.UseSqlite(
                    string.IsNullOrWhiteSpace(connectionString)
                        ? "Data Source=defendex-demo.db"
                        : connectionString);
            }
        });

        services
            .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddEntityFrameworkStores<DefendexDbContext>()
            .AddDefaultTokenProviders();

        services.Configure<WazuhOptions>(configuration.GetSection(WazuhOptions.SectionName));
        var wazuh = configuration.GetSection(WazuhOptions.SectionName).Get<WazuhOptions>()
                    ?? new WazuhOptions();
        var timeout = TimeSpan.FromSeconds(Math.Clamp(wazuh.TimeoutSeconds, 5, 120));

        // Default HttpClient handler: TLS certificate validation stays enabled.
        services.AddHttpClient<IWazuhIndexerClient, WazuhIndexerClient>(client =>
        {
            client.Timeout = timeout;
        });
        services.AddHttpClient<IWazuhManagerClient, WazuhManagerClient>(client =>
        {
            client.Timeout = timeout;
        });

        services.AddScoped<ISyntheticTelemetryAdapter, SyntheticTelemetryAdapter>();
        services.AddScoped<ITelemetryIngestionService, TelemetryIngestionService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<IIncidentService, IncidentService>();
        services.AddScoped<IAssetService, AssetService>();
        services.AddScoped<IVulnerabilityService, VulnerabilityService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IAdminService, AdminService>();

        return services;
    }
}
