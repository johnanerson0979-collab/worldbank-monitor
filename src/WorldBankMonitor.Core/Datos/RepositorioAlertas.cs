using Dapper;
using WorldBankMonitor.Core.Modelos;

namespace WorldBankMonitor.Core.Datos;

// Crea, lista y resuelve las alertas generadas por el motor de reglas
public class RepositorioAlertas
{
    private readonly ConexionMySql _conexion;
    public RepositorioAlertas(ConexionMySql conexion) { _conexion = conexion; }

    // Crea la alerta solo si no hay otra activa de la misma regla para esa corrida
    public async Task CrearSiNoExisteAsync(int reglaId, long? corridaId, string nivel, string mensaje)
    {
        const string sql = @"
            INSERT INTO alertas (regla_id, corrida_id, nivel, mensaje)
            SELECT @reglaId, @corridaId, @nivel, @mensaje
            WHERE NOT EXISTS (
                SELECT 1 FROM alertas
                WHERE regla_id = @reglaId
                  AND (corrida_id = @corridaId OR (corrida_id IS NULL AND @corridaId IS NULL))
                  AND resuelta = 0);";
        await using var con = _conexion.Crear();
        await con.ExecuteAsync(sql, new { reglaId, corridaId, nivel, mensaje });
    }

    public async Task<IEnumerable<Alerta>> ObtenerAsync(bool soloActivas, int cantidad)
    {
        const string sql = @"
            SELECT a.*, r.codigo AS reglaCodigo, r.nombre AS reglaNombre
            FROM alertas a
            INNER JOIN reglas_monitor r ON r.id = a.regla_id
            WHERE (@soloActivas = 0 OR a.resuelta = 0)
            ORDER BY a.creada_en DESC
            LIMIT @cantidad;";
        await using var con = _conexion.Crear();
        return await con.QueryAsync<Alerta>(sql, new { soloActivas = soloActivas ? 1 : 0, cantidad });
    }

    // Resuelve todas las alertas activas de la regla, sin importar de qué corrida vinieron.
    // (Antes comparaba corrida_id con NULL, que en SQL nunca es verdadero.)
    public async Task ResolverAsync(int reglaId, long? corridaId)
    {
        const string sql = @"
            UPDATE alertas SET resuelta = 1, resuelta_en = UTC_TIMESTAMP()
            WHERE regla_id = @reglaId AND resuelta = 0;";
        await using var con = _conexion.Crear();
        await con.ExecuteAsync(sql, new { reglaId });
    }
}
