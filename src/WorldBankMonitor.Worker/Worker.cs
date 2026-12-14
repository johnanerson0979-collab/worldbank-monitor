using WorldBankMonitor.Worker.Servicios;

namespace WorldBankMonitor.Worker;

// Corre el Motor de reglas al arrancar y luego cada N minutos.
// EJECUTAR_UNA_VEZ=true: una sola evaluación y cierra.
public class Worker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<Worker> _logger;

    public Worker(IServiceScopeFactory scopeFactory, IHostApplicationLifetime lifetime, ILogger<Worker> logger)
    {
        _scopeFactory = scopeFactory;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var unaVez = Environment.GetEnvironmentVariable("EJECUTAR_UNA_VEZ") == "true";
        var minutos = int.TryParse(Environment.GetEnvironmentVariable("INTERVALO_EVALUACION_MINUTOS"), out var m) ? m : 5;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var motor = scope.ServiceProvider.GetRequiredService<MotorReglas>();
                await motor.EvaluarTodoAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falló una iteración del Worker del monitor");
            }

            if (unaVez)
            {
                _lifetime.StopApplication();
                break;
            }

            try { await Task.Delay(TimeSpan.FromMinutes(minutos), ct); }
            catch (OperationCanceledException) { break; }
        }
    }
}
