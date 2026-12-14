using Dapper;
using WorldBankMonitor.Core.Modelos;

namespace WorldBankMonitor.Core.Datos;

// Consultas de solo lectura sobre la tabla corridas_auditoria del P1.
public class RepositorioCorridas
{
    private readonly ConexionMySql _conexion;

    public RepositorioCorridas(ConexionMySql conexion)
    {
        _conexion = conexion;
    }

    // Última corrida registrada (o null si no hay ninguna)
    public async Task<Corrida?> ObtenerUltimaAsync()
    {
        const string sql = @"
            SELECT * FROM corridas_auditoria
            ORDER BY fecha_inicio DESC
            LIMIT 1;";

        await using var con = _conexion.Crear();
        return await con.QueryFirstOrDefaultAsync<Corrida>(sql);
    }

    // Las últimas N corridas, de la más reciente a la más antigua
    public async Task<IEnumerable<Corrida>> ObtenerUltimasAsync(int cantidad)
    {
        const string sql = @"
            SELECT * FROM corridas_auditoria
            ORDER BY fecha_inicio DESC
            LIMIT @cantidad;";

        await using var con = _conexion.Crear();
        return await con.QueryAsync<Corrida>(sql, new { cantidad });
    }

    // Media de duración y de filas cargadas de las N corridas anteriores a una dada
    // (excluye la corrida actual para no contaminar la referencia)
    public async Task<(decimal mediaDuracion, decimal mediaFilas)> ObtenerMediasAnterioresAsync(long corridaId, int ventana)
    {
        const string sql = @"
            SELECT
                COALESCE(AVG(duracion_segundos), 0) AS mediaDuracion,
                COALESCE(AVG(filas_cargadas), 0)     AS mediaFilas
            FROM (
                SELECT duracion_segundos, filas_cargadas
                FROM corridas_auditoria
                WHERE id < @corridaId AND estado = 'EXITOSA'
                ORDER BY id DESC
                LIMIT @ventana
            ) t;";

        await using var con = _conexion.Crear();
        var fila = await con.QuerySingleAsync<(decimal, decimal)>(sql, new { corridaId, ventana });
        return fila;
    }

    // Horas desde la última corrida (para regla de frescura)
    public async Task<double?> HorasDesdeUltimaAsync()
    {
        const string sql = @"
            SELECT TIMESTAMPDIFF(MINUTE, MAX(fecha_inicio), UTC_TIMESTAMP()) / 60.0
            FROM corridas_auditoria;";

        await using var con = _conexion.Crear();
        var valor = await con.ExecuteScalarAsync<double?>(sql);
        return valor;
    }
}
