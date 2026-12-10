using Estoka.Application.Abstractions;
using Estoka.Application.Sales;
using Estoka.Application.Security;
using Estoka.Infrastructure.Exports;
using Estoka.Infrastructure.Identity;
using Estoka.Infrastructure.Persistence;
using Estoka.Infrastructure.Persistence.Interceptors;
using Estoka.Infrastructure.Seed;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Estoka.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        var raw = configuration.GetConnectionString("Default")
                  ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Default' não configurada.");
        var requireSsl = configuration.GetValue("Database:RequireSsl", environment.IsProduction());
        var connectionString = ConnectionStringHelper.Normalize(raw, requireSsl);

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddScoped<AuditSaveChangesInterceptor>();

        // ? Scoped factory: each operation creates its own DbContext, but the interceptor
        // ? is resolved in the current scope (and sees the logged-in user). It also registers AppDbContext as Scoped.
        services.AddDbContextFactory<AppDbContext>((sp, options) =>
        {
            ConfigureDbContext(options, connectionString);
            options.AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>());
            if (environment.IsDevelopment()) options.EnableSensitiveDataLogging();
        }, ServiceLifetime.Scoped);
        services.AddScoped<IAppDbContextFactory, AppDbContextFactory>();

        services.AddIdentityCore<AppUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireNonAlphanumeric = true;
                o.Lockout.MaxFailedAccessAttempts = 10;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager<AppSignInManager>()
            .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
            .AddDefaultTokenProviders()
            .AddErrorDescriber<PortugueseIdentityErrorDescriber>();

        // ! QuestPDF: Community license (free for companies with annual revenue < US$ 1M and for open source projects).
        QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
        services.AddSingleton<IOrderDocumentRenderer, OrderPdfRenderer>();
        services.AddSingleton<Application.Reports.IReportExporter, ReportExporter>();
        services.AddScoped<Application.Users.IUserAdminService, UserAdminService>();

        services.Configure<DemoOptions>(configuration.GetSection(DemoOptions.Section));
        services.AddScoped<IdentitySeeder>();
        services.AddScoped<DemoDataSeeder>();
        services.AddHostedService<DemoResetBackgroundService>();

        return services;
    }

    internal static void ConfigureDbContext(DbContextOptionsBuilder options, string connectionString)
        => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            // ? Intentional: orders/movements of deleted customers and products (soft delete) use IgnoreQueryFilters.
            .ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
}
