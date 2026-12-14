using MySqlConnector;

namespace WorldBankMonitor.Core.Datos;

public class ConexionMySql
{
    static ConexionMySql()
    {
        Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    private readonly string _cadenaConexion;

    public ConexionMySql()
    {
        var host = Environment.GetEnvironmentVariable("MYSQL_HOST") ?? "localhost";
        var puerto = Environment.GetEnvironmentVariable("MYSQL_PORT") ?? "3306";
        var baseDatos = Environment.GetEnvironmentVariable("MYSQL_DATABASE") ?? "worldbank_elt";
        var usuario = Environment.GetEnvironmentVariable("MYSQL_USER") ?? "elt_user";
        var clave = Environment.GetEnvironmentVariable("MYSQL_PASSWORD") ?? "";

        _cadenaConexion =
            $"Server={host};Port={puerto};Database={baseDatos};User ID={usuario};Password={clave};" +
            "AllowUserVariables=true;DefaultCommandTimeout=60;SslMode=Preferred";
    }

    public MySqlConnection Crear() => new MySqlConnection(_cadenaConexion);
}
