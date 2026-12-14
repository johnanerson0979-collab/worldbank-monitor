using Dapper;
using WorldBankMonitor.Core.Modelos;

namespace WorldBankMonitor.Core.Datos;

// DTOs de lectura que devuelve la API al dashboard
public record ResumenDto(
    string EstadoGeneral,          // OK, WARN, CRITICA
    long? UltimaCorridaId,
    string? UltimaCorridaEstado,
    DateTime? UltimaCorridaFecha,
    decimal? UltimaDuracionSegundos,
    int AlertasActivas,
    int AlertasCriticas,
    int CorridasTotales,
    int CorridasFallidas);

public record CorridaResumenDto(
    long Id,
    DateTime FechaInicio,
    DateTime? FechaFin,
    string Estado,
    int FilasExtraidas,
    int FilasCargadas,
    int FilasConNulos,
    decimal? DuracionSegundos);

// Consultas de agregación para el dashboard del Monitor
public class ConsultasMonitor
{
    private readonly ConexionMySql _conexion;

    public ConsultasMonitor(ConexionMySql conexion)
    {
        _conexion = conexion;
    }

    // Resumen general para los KPIs del dashboard
    public async Task<ResumenDto> ObtenerResumenAsync()
    {
        const string sql = @"
            SELECT
                (SELECT estado FROM corridas_auditoria ORDER BY fecha_inicio DESC LIMIT 1) AS ultimaCorridaEstado,
                (SELECT id     FROM corridas_auditoria ORDER BY fecha_inicio DESC LIMIT 1) AS ultimaCorridaId,
                (SELECT fecha_inicio FROM corridas_auditoria ORDER BY fecha_inicio DESC LIMIT 1) AS ultimaCorridaFecha,
                (SELECT duracion_segundos FROM corridas_auditoria ORDER BY fecha_inicio DESC LIMIT 1) AS ultimaDuracionSegundos,
                (SELECT COUNT(*) FROM alertas WHERE resuelta = 0) AS alertasActivas,
                (SELECT COUNT(*) FROM alertas WHERE resuelta = 0 AND nivel = 'CRITICA') AS alertasCriticas,
                (SELECT COUNT(*) FROM corridas_auditoria) AS corridasTotales,
                (SELECT COUNT(*) FROM corridas_auditoria WHERE estado = 'FALLIDA') AS corridasFallidas;";

        await using var con = _conexion.Crear();
        var raw = await con.QuerySingleAsync<dynamic>(sql);

        int activas = (int)(long)raw.alertasActivas;
        int criticas = (int)(long)raw.alertasCriticas;
        string estadoGeneral = criticas > 0 ? "CRITICA" : activas > 0 ? "WARN" : "OK";

        return new ResumenDto(
            EstadoGeneral: estadoGeneral,
            UltimaCorridaId: (long?)raw.ultimaCorridaId,
            UltimaCorridaEstado: (string?)raw.ultimaCorridaEstado,
            UltimaCorridaFecha: (DateTime?)raw.ultimaCorridaFecha,
            UltimaDuracionSegundos: (decimal?)raw.ultimaDuracionSegundos,
            AlertasActivas: activas,
            AlertasCriticas: criticas,
            CorridasTotales: (int)(long)raw.corridasTotales,
            CorridasFallidas: (int)(long)raw.corridasFallidas);
    }

    // Lista de corridas para el gráfico de duración y la tabla
    public async Task<IEnumerable<CorridaResumenDto>> ObtenerCorridasAsync(int cantidad)
    {
        const string sql = @"
            SELECT id AS Id,
                   fecha_inicio AS FechaInicio,
                   fecha_fin AS FechaFin,
                   estado AS Estado,
                   filas_extraidas AS FilasExtraidas,
                   filas_cargadas AS FilasCargadas,
                   filas_con_nulos AS FilasConNulos,
                   duracion_segundos AS DuracionSegundos
            FROM corridas_auditoria
            ORDER BY fecha_inicio DESC
            LIMIT @cantidad;";

        await using var con = _conexion.Crear();
        return await con.QueryAsync<CorridaResumenDto>(sql, new { cantidad });
    }
}
