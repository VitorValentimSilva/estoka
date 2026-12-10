using Estoka.Application.Common;
using Estoka.Infrastructure.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Estoka.Infrastructure.Seed;

/// <summary>
/// Recreates the demo data every day at <see cref="DemoOptions.ResetHour"/>h (Brasília).
/// Free hosting (e.g. Render) "sleeps" when idle, so the process may not be up at that time:
/// on startup, if the last recorded reset is older than the most recent scheduled time, the reset runs right away.
/// </summary>
public sealed class DemoResetBackgroundService(
    IServiceScopeFactory scopeFactory, IOptions<DemoOptions> options, TimeProvider clock, ILogger<DemoResetBackgroundService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;

        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var last = await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().GetLastResetAsync(stoppingToken);
            if (IsResetDue(last, clock.GetUtcNow(), options.Value.ResetHour))
            {
                logger.LogInformation("Reset da demonstração atrasado (último: {Last}); executando agora", last);
                await ResetAsync(stoppingToken);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falha ao verificar o reset pendente da demonstração");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = NextRun(clock.GetUtcNow(), options.Value.ResetHour) - clock.GetUtcNow();
            logger.LogInformation("Próximo reset da demonstração em {Delay}", delay);
            try
            {
                await Task.Delay(delay, clock, stoppingToken);
                await ResetAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falha ao recriar os dados de demonstração");
            }
        }
    }

    private async Task ResetAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<CurrentUser>().SetPrincipal(CurrentUser.System());
        await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().ResetAsync(ct);
        var identity = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();
        await identity.EnsureDemoUsersAsync(options.Value.Password);
        var removed = await identity.RemoveNonDemoUsersAsync();
        logger.LogInformation("Dados de demonstração recriados ({Removed} usuário(s) criados por visitantes removidos)", removed);
    }

    /// <summary>Next occurrence of <paramref name="hour"/>:00 Brasília time, in UTC.</summary>
    public static DateTimeOffset NextRun(DateTimeOffset nowUtc, int hour)
    {
        var today = BrazilTime.DateOf(nowUtc);
        var candidate = BrazilTime.StartOfDayUtc(today).AddHours(hour);
        return candidate > nowUtc ? candidate : BrazilTime.StartOfDayUtc(today.AddDays(1)).AddHours(hour);
    }

    /// <summary>Most recent (already past) occurrence of <paramref name="hour"/>:00 in Brasília.</summary>
    public static DateTimeOffset PreviousRun(DateTimeOffset nowUtc, int hour) => NextRun(nowUtc, hour).AddDays(-1);

    /// <summary>The reset is pending if it never ran or if the last one happened before the most recent scheduled time.</summary>
    public static bool IsResetDue(DateTimeOffset? lastReset, DateTimeOffset nowUtc, int hour)
        => lastReset is null || lastReset < PreviousRun(nowUtc, hour);
}
