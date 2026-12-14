using Dapper;
using WorldBankMonitor.Core.Modelos;

namespace WorldBankMonitor.Core.Datos;

// Escritura y lectura de alertas.
public class RepositorioAlertas
{
    private readonly ConexionMySql _conexion;

    public RepositorioAlertas(ConexionMySql conexion)
    {
        _conexion = conexion;
    }

    // Inserta una alerta si no existe ya una idéntica sin resolver
    // (misma regla + misma corrida). Así el Worker puede correr varias veces
    // sin duplicar alertas.
    public async Task CrearSiNoExisteAsync(int reglaId, long? corridaId, string nivel, string mensaje)
    {
        const string sql = @"
            INSERT INTO alertas (regla_id, corrida_id, nivel, mensaje)
            SELECT @reglaId, @corridaId, @nivel, @mensaje
            WHERE NOT EXISTS (
                SELECT 1 FROM alertas
                WHERE regla_id = @reglaId
                  AND (corrida_id = @corridaId OR (corrida_id IS NULL AND @corridaId IS NULL))
                  AND resuelta = 0
            );";

        await using var con = _conexion.Crear();
        await con.ExecuteAsync(sql, new { reglaId, corridaId, nivel, mensaje });
    }

    // Lista de alertas (por defecto, solo las no resueltas)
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

    // Marca como resueltas las alertas activas de una regla sobre una corrida concreta.
    // Se usa cuando una regla deja de cumplirse.
    public async Task ResolverAsync(int reglaId, long? corridaId)
    {
        const string sql = @"
            UPDATE alertas
            SET resuelta = 1, resuelta_en = UTC_TIMESTAMP()
            WHERE regla_id = @reglaId
              AND (corrida_id = @corridaId OR (corrida_id IS NULL AND @corridaId IS NULL))
              AND resuelta = 0;";

        await using var con = _conexion.Crear();
        await con.ExecuteAsync(sql, new { reglaId, corridaId });
    }
}
