using Microsoft.Data.SqlClient;

namespace SqlServerDocMcp;

/// <summary>
/// Crea conexiones a SQL Server leyendo la configuracion desde variables de entorno.
///
/// Variables requeridas:
///   SQL_SERVER              - hostname o IP del servidor (default: localhost)
///   SQL_DATABASE            - nombre de la base de datos
///
/// Variables opcionales:
///   SQL_PORT                - puerto TCP (default: 1433)
///   SQL_TRUSTED_CONNECTION  - true para usar Windows Auth / Trusted Connection (default: false)
///   SQL_USER                - usuario SQL (ignorado si SQL_TRUSTED_CONNECTION=true)
///   SQL_PASSWORD            - contrasena SQL (ignorado si SQL_TRUSTED_CONNECTION=true)
///   SQL_ENCRYPT             - true|false (default: false)
///   SQL_TRUST_CERT          - true|false (default: true)
///   SQL_CONNECTION_TIMEOUT  - segundos (default: 15)
/// </summary>
public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory()
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = $"{Env("SQL_SERVER", "localhost")},{Env("SQL_PORT", "1433")}",
            InitialCatalog = Env("SQL_DATABASE") ?? throw new InvalidOperationException("La variable de entorno SQL_DATABASE es requerida."),
            Encrypt = bool.Parse(Env("SQL_ENCRYPT", "false")!),
            TrustServerCertificate = bool.Parse(Env("SQL_TRUST_CERT", "true")!),
            ConnectTimeout = int.Parse(Env("SQL_CONNECTION_TIMEOUT", "15")!),
            ApplicationName = "SqlServerDocMcp",
        };

        var trustedConnection = bool.Parse(Env("SQL_TRUSTED_CONNECTION", "false")!);
        var user = Env("SQL_USER");
        var password = Env("SQL_PASSWORD");

        if (trustedConnection || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
        {
            // Windows Authentication / Trusted Connection
            builder.IntegratedSecurity = true;
        }
        else
        {
            // SQL Server Authentication
            builder.UserID = user;
            builder.Password = password;
            builder.IntegratedSecurity = false;
        }

        _connectionString = builder.ConnectionString;
    }

    public SqlConnection CreateConnection() => new(_connectionString);

    private static string? Env(string name, string? defaultValue = null) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : defaultValue;
}