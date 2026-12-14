using Dapper;
using WorldBankMonitor.Core.Modelos;

namespace WorldBankMonitor.Core.Datos;

// Lectura de reglas activas y actualización de umbrales.
public class RepositorioReglas
{
    private readonly ConexionMySql _conexion;

    public RepositorioReglas(ConexionMySql conexion)
    {
        _conexion = conexion;
    }

    public async Task<IEnumerable<ReglaMonitor>> ObtenerActivasAsync()
    {
        const string sql = "SELECT * FROM reglas_monitor WHERE activa = 1 ORDER BY id;";
        await using var con = _conexion.Crear();
        return await con.QueryAsync<ReglaMonitor>(sql);
    }
}
