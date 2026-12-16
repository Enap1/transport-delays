using Microsoft.Extensions.Hosting;
using Npgsql;
using server.Data;

namespace server.Services
{
    public class JourneyBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        private readonly ILogger<JourneyBackgroundService> _logger;

        public JourneyBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<JourneyBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var cycle = RunCycleAsync(stoppingToken);

                    // odczyt Exception, żeby błąd porzuconego cyklu nie trafił do UnobservedTaskException
                    _ = cycle.ContinueWith(
                        t => t.Exception,
                        CancellationToken.None,
                        TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                        TaskScheduler.Default);

                    // WaitAsync, bo Npgsql ignoruje token podczas handshake
                    // i zatrzymanie czekałoby do Timeout z connection stringa
                    await cycle.WaitAsync(stoppingToken);
                }
                catch (Exception) when (stoppingToken.IsCancellationRequested)
                {
                    // zatrzymanie aplikacji - przerwane zapytanie to nie błąd
                    break;
                }
                catch (Exception ex)
                {
                    LogFailure(ex);
                }

                //  sprawdzaj co 10 minut
                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
        }

        // Scope należy do cyklu: porzucony przy zatrzymaniu zwalnia go dopiero po końcu zapytania.
        private async Task RunCycleAsync(CancellationToken stoppingToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var journeyService = new JourneyService(context);

            await journeyService.CheckConnectionsAsync(stoppingToken);
        }

        // Bez ex.Message i bez przekazywania ex do loggera:
        // treść wyjątku Npgsql może zawierać connection string z hasłem.
        private void LogFailure(Exception exception)
        {
            var chain = new List<Exception>();
            for (var current = exception; current != null; current = current.InnerException)
            {
                chain.Add(current);
            }

            _logger.LogError(
                "Sprawdzanie przesiadek nieudane. Typ: {ExceptionType}, SqlState: {SqlState}\n{StackTrace}",
                string.Join(" -> ", chain.Select(e => e.GetType().FullName)),
                chain.OfType<PostgresException>().FirstOrDefault()?.SqlState ?? "brak",
                string.Join("\n--- inner ---\n", chain.Select(e => e.StackTrace)));
        }
    }
}
