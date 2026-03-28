using System.ComponentModel;
using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using ModelContextProtocol.Server;

namespace SqlServerDocMcp;

// ─── Parametros de las herramientas ──────────────────────────────────────────

public sealed record TablesDocParams(
    [property: Description("Filtra por nombre de esquema (coincidencia exacta, ej. 'dbo'). Omitir para todos los esquemas.")]
    string? Schema = null,

    [property: Description("Filtra por nombre de tabla (coincidencia parcial/LIKE). Omitir para todas las tablas.")]
    string? TableName = null,

    [property: Description("Si es true, retorna solo tablas que ya tienen descripcion. Default: false.")]
    bool OnlyDocumented = false
);

public sealed record ColumnsDocParams(
    [property: Description("Filtra por nombre de esquema (coincidencia exacta, ej. 'dbo'). Omitir para todos los esquemas.")]
    string? Schema = null,

    [property: Description("Filtra por nombre de tabla (coincidencia parcial/LIKE). Omitir para todas las tablas.")]
    string? TableName = null,

    [property: Description("Si es true, retorna solo columnas a las que les falta al menos un campo (Descripcion, DataType u Obfuscation). Default: false.")]
    bool OnlyMissing = false
);

// ─── Herramientas MCP ────────────────────────────────────────────────────────

[McpServerToolType]
public sealed class DocumentationTools(SqlConnectionFactory factory)
{
    private static readonly JsonSerializerOptions JsonOptions =
        new() { WriteIndented = true };

    [McpServerTool(Name = "get_tables_documentation")]
    [Description(
        "Obtiene la documentacion de las tablas de usuario en la base de datos SQL Server. " +
        "Cada fila incluye: Schema, TableName, Description (extended property MS_Description) " +
        "y el flag HasDescription. Admite filtros opcionales por esquema y nombre de tabla.")]
    public async Task<string> GetTablesDocumentation(
        TablesDocParams parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = SqlQueries.TablesDocumentation;
        command.CommandType = CommandType.Text;

        command.Parameters.Add(new SqlParameter("@Schema",         SqlDbType.NVarChar, 128) { Value = (object?)parameters.Schema    ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@TableName",      SqlDbType.NVarChar, 128) { Value = (object?)parameters.TableName ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@OnlyDocumented", SqlDbType.Bit)           { Value = parameters.OnlyDocumented });

        var rows = await ReadRowsAsync(command, cancellationToken);

        var documented   = rows.Count(r => r.TryGetValue("HasDescription", out var v) && Convert.ToInt32(v) == 1);
        var undocumented = rows.Count - documented;

        return
            $"Se encontraron {rows.Count} tabla(s). Documentadas: {documented}, Sin documentar: {undocumented}.\n\n" +
            JsonSerializer.Serialize(rows, JsonOptions);
    }

    [McpServerTool(Name = "get_columns_documentation")]
    [Description(
        "Obtiene la documentacion a nivel de columna de las tablas de usuario en SQL Server. " +
        "Cada fila contiene: Schema, TableName, ColumnOrder, ColumnName, SqlDataType, MaxLength, " +
        "IsNullable, Description (MS_Description), DataType (Sensible | Privado | SemiPrivado | Publico), " +
        "Obfuscation (metodo de ofuscacion), ObfuscationScript (expresion SQL para enmascarar el valor), " +
        "y los flags MissingDescription / MissingDataType / MissingObfuscation. " +
        "Usar OnlyMissing=true para identificar columnas que aun requieren documentacion.")]
    public async Task<string> GetColumnsDocumentation(
        ColumnsDocParams parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = SqlQueries.ColumnsDocumentation;
        command.CommandType = CommandType.Text;

        command.Parameters.Add(new SqlParameter("@Schema",      SqlDbType.NVarChar, 128) { Value = (object?)parameters.Schema    ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@TableName",   SqlDbType.NVarChar, 128) { Value = (object?)parameters.TableName ?? DBNull.Value });
        command.Parameters.Add(new SqlParameter("@OnlyMissing", SqlDbType.Bit)           { Value = parameters.OnlyMissing });

        var rows = await ReadRowsAsync(command, cancellationToken);

        var missingDesc   = rows.Count(r => r.TryGetValue("MissingDescription", out var v) && Convert.ToInt32(v) == 1);
        var missingType   = rows.Count(r => r.TryGetValue("MissingDataType",    out var v) && Convert.ToInt32(v) == 1);
        var missingObfusc = rows.Count(r => r.TryGetValue("MissingObfuscation", out var v) && Convert.ToInt32(v) == 1);

        return
            $"Se encontraron {rows.Count} columna(s). " +
            $"Sin descripcion: {missingDesc}, Sin DataType: {missingType}, Sin Obfuscation: {missingObfusc}.\n\n" +
            JsonSerializer.Serialize(rows, JsonOptions);
    }

    private static async Task<List<Dictionary<string, object?>>> ReadRowsAsync(
        SqlCommand command,
        CancellationToken cancellationToken)
    {
        var rows = new List<Dictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var row = new Dictionary<string, object?>(reader.FieldCount);
            for (int i = 0; i < reader.FieldCount; i++)
                row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);

            rows.Add(row);
        }

        return rows;
    }
}
