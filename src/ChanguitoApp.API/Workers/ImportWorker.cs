using System.Globalization;
using ChanguitoApp.Application.Import;
using ChanguitoApp.Application.Interfaces.Import;
using Microsoft.Extensions.Options;

namespace ChanguitoApp.API.Workers
{
    /// <summary>
    /// Corre las cargas automáticas (RNF-03): una vez por día a la hora configurada
    /// y cada vez que un admin pide una con POST /api/imports/{source}/run.
    /// Las corridas son de a una, nunca en paralelo.
    /// </summary>
    public class ImportWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IImportQueue _queue;
        private readonly ImportOptions _options;
        private readonly ILogger<ImportWorker> _logger;

        public ImportWorker(
            IServiceScopeFactory scopeFactory,
            IImportQueue queue,
            IOptions<ImportOptions> options,
            ILogger<ImportWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _queue = queue;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var dailyAt = ParseDailyAt(_options.Schedule.DailyAtUtc);
            Task<ImportRequest>? pendingRequest = null;

            while (!stoppingToken.IsCancellationRequested)
            {
                pendingRequest ??= _queue.DequeueAsync(stoppingToken).AsTask();

                var waitForSchedule = _options.Schedule.Enabled
                    ? Task.Delay(TimeUntilNext(dailyAt), stoppingToken)
                    : Task.Delay(Timeout.Infinite, stoppingToken);

                try
                {
                    var finished = await Task.WhenAny(pendingRequest, waitForSchedule);

                    if (finished == pendingRequest)
                    {
                        var request = await pendingRequest;
                        pendingRequest = null;
                        await RunAsync(request.Source, request.Force, stoppingToken);
                    }
                    else
                    {
                        await waitForSchedule; // propaga la cancelación si la hubo
                        foreach (var source in _options.Schedule.Sources)
                            await RunAsync(source, force: false, stoppingToken);
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
            }
        }

        private async Task RunAsync(string source, bool force, CancellationToken ct)
        {
            try
            {
                // El worker es singleton y el UnitOfWork/DbContext son scoped: un scope por corrida
                using var scope = _scopeFactory.CreateScope();
                var import = scope.ServiceProvider.GetRequiredService<IImportService>();
                _logger.LogInformation("Arranca la importación {Source}", source);
                await import.RunAsync(source, force, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Nunca dejar que una carga tire abajo la API
                _logger.LogError(ex, "Falló la importación {Source}", source);
            }
        }

        private static TimeOnly ParseDailyAt(string? value)
            => TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)
                ? t
                : new TimeOnly(7, 0);

        /// <summary>Tiempo hasta la próxima ocurrencia de la hora UTC indicada.</summary>
        public static TimeSpan TimeUntilNext(TimeOnly dailyAtUtc, DateTime? nowUtc = null)
        {
            var now = nowUtc ?? DateTime.UtcNow;
            var next = now.Date + dailyAtUtc.ToTimeSpan();
            if (next <= now) next = next.AddDays(1);
            return next - now;
        }
    }
}
