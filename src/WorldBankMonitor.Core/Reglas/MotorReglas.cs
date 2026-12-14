using WorldBankMonitor.Core.Datos;
using WorldBankMonitor.Core.Modelos;

using Microsoft.Extensions.Logging;

namespace WorldBankMonitor.Core.Reglas;

// Evalúa cada regla activa contra las corridas del P1 y genera alertas.
// Se llama una vez por ejecución del Worker.
public class MotorReglas
{
    private const int VentanaPromedio = 10;   // filas usadas para media móvil

    private readonly RepositorioCorridas _corridas;
    private readonly RepositorioReglas _reglas;
    private readonly RepositorioAlertas _alertas;
    private readonly ILogger<MotorReglas> _logger;

    public MotorReglas(
        RepositorioCorridas corridas,
        RepositorioReglas reglas,
        RepositorioAlertas alertas,
        ILogger<MotorReglas> logger)
    {
        _corridas = corridas;
        _reglas = reglas;
        _alertas = alertas;
        _logger = logger;
    }

    public async Task EvaluarTodoAsync(CancellationToken ct)
    {
        var ultima = await _corridas.ObtenerUltimaAsync();
        if (ultima is null)
        {
            _logger.LogWarning("No hay corridas en la tabla; no se evalúan reglas");
            return;
        }

        _logger.LogInformation("Evaluando reglas sobre la corrida {CorridaId} ({Estado})", ultima.Id, ultima.Estado);

        var activas = (await _reglas.ObtenerActivasAsync()).ToList();
        foreach (var regla in activas)
        {
            if (ct.IsCancellationRequested) break;
            try
            {
                await EvaluarReglaAsync(regla, ultima, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falló la evaluación de la regla {Codigo}", regla.Codigo);
            }
        }
    }

    private async Task EvaluarReglaAsync(ReglaMonitor regla, Corrida ultima, CancellationToken ct)
    {
        switch (regla.Tipo)
        {
            case "FALLA":
                await EvaluarFallaAsync(regla, ultima);
                break;
            case "DURACION":
                await EvaluarDuracionAsync(regla, ultima);
                break;
            case "NULOS":
                await EvaluarNulosAsync(regla, ultima);
                break;
            case "FRESCURA":
                await EvaluarFrescuraAsync(regla);
                break;
            case "VOLUMEN":
                await EvaluarVolumenAsync(regla, ultima);
                break;
            default:
                _logger.LogWarning("Regla con tipo desconocido: {Tipo}", regla.Tipo);
                break;
        }
    }

    // 1. Cualquier corrida FALLIDA genera alerta CRITICA
    private async Task EvaluarFallaAsync(ReglaMonitor regla, Corrida ultima)
    {
        if (ultima.Estado == "FALLIDA")
        {
            await _alertas.CrearSiNoExisteAsync(
                regla.Id, ultima.Id, "CRITICA",
                $"Corrida {ultima.Id} falló: {ultima.MensajeError ?? "sin detalle"}");
        }
        else
        {
            await _alertas.ResolverAsync(regla.Id, null);
        }
    }

    // 2. Duración mayor a umbral × media de las 10 anteriores
    private async Task EvaluarDuracionAsync(ReglaMonitor regla, Corrida ultima)
    {
        if (ultima.DuracionSegundos is null) return;

        var (media, _) = await _corridas.ObtenerMediasAnterioresAsync(ultima.Id, VentanaPromedio);
        if (media <= 0) return;   // sin base de comparación

        var factor = (decimal)ultima.DuracionSegundos / media;
        if (factor > regla.Umbral)
        {
            await _alertas.CrearSiNoExisteAsync(
                regla.Id, ultima.Id, "WARN",
                $"Duración {ultima.DuracionSegundos:F1}s excede {regla.Umbral}× la media ({media:F1}s)");
        }
        else
        {
            await _alertas.ResolverAsync(regla.Id, null);
        }
    }

    // 3. Porcentaje de nulos sobre filas extraídas
    private async Task EvaluarNulosAsync(ReglaMonitor regla, Corrida ultima)
    {
        if (ultima.FilasExtraidas == 0) return;

        var pct = (decimal)ultima.FilasConNulos / ultima.FilasExtraidas * 100;
        if (pct > regla.Umbral)
        {
            await _alertas.CrearSiNoExisteAsync(
                regla.Id, ultima.Id, "WARN",
                $"Porcentaje de nulos {pct:F2}% supera el umbral {regla.Umbral}%");
        }
        else
        {
            await _alertas.ResolverAsync(regla.Id, null);
        }
    }

    // 4. No hay corridas en las últimas N horas
    private async Task EvaluarFrescuraAsync(ReglaMonitor regla)
    {
        var horas = await _corridas.HorasDesdeUltimaAsync();
        if (horas is null || horas > (double)regla.Umbral)
        {
            var detalle = horas is null ? "sin corridas registradas" : $"{horas:F1} h desde la última";
            await _alertas.CrearSiNoExisteAsync(
                regla.Id, null, "CRITICA",
                $"Pipeline inactivo: {detalle} (umbral {regla.Umbral} h)");
        }
        else
        {
            await _alertas.ResolverAsync(regla.Id, null);
        }
    }

    // 5. Filas cargadas menores a umbral × media de las 10 anteriores
    private async Task EvaluarVolumenAsync(ReglaMonitor regla, Corrida ultima)
    {
        var (_, mediaFilas) = await _corridas.ObtenerMediasAnterioresAsync(ultima.Id, VentanaPromedio);
        if (mediaFilas <= 0) return;

        var factor = (decimal)ultima.FilasCargadas / mediaFilas;
        if (factor < regla.Umbral)
        {
            await _alertas.CrearSiNoExisteAsync(
                regla.Id, ultima.Id, "WARN",
                $"Carga de {ultima.FilasCargadas} filas es {factor:P0} de la media ({mediaFilas:F0})");
        }
        else
        {
            await _alertas.ResolverAsync(regla.Id, null);
        }
    }
}
