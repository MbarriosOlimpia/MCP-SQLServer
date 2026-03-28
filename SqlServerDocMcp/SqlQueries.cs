namespace SqlServerDocMcp;

internal static class SqlQueries
{
    /// <summary>
    /// Query 1 - Documentacion de tablas via extended properties.
    /// Mejoras: retorna TODAS las tablas, agrega HasDescription, soporta filtros opcionales.
    /// </summary>
    public const string TablesDocumentation = """
        SELECT
            s.name                                                          AS [Schema],
            t.name                                                          AS [TableName],
            CAST(ISNULL(ep.value, N'') AS NVARCHAR(MAX))                   AS [Description],
            CASE WHEN ep.value IS NOT NULL THEN 1 ELSE 0 END                AS [HasDescription]
        FROM
            sys.tables t
            INNER JOIN sys.schemas s
                ON t.schema_id = s.schema_id
            LEFT JOIN sys.extended_properties ep
                ON  ep.major_id  = t.object_id
                AND ep.minor_id  = 0
                AND ep.name      = 'MS_Description'
        WHERE
            t.name NOT IN ('sysdiagrams')
            AND (@Schema        IS NULL OR s.name = @Schema)
            AND (@TableName     IS NULL OR t.name LIKE '%' + @TableName + '%')
            AND (@OnlyDocumented = 0    OR ep.value IS NOT NULL)
        ORDER BY
            s.name,
            t.name;
        """;

    /// <summary>
    /// Query 2 - Documentacion de columnas via extended properties.
    /// Mejoras: retorna TODAS las columnas por defecto, agrega tipo SQL, flags de completitud,
    /// correccion de MaxLength para nchar/nvarchar.
    /// DataType esperado: Sensible | Privado | SemiPrivado | Publico
    /// Obfuscation: nombre del metodo de ofuscacion aplicado a la columna.
    /// ObfuscationScript: expresion SQL usada como mascara/transformacion.
    /// </summary>
    public const string ColumnsDocumentation = """
        SELECT
            s.name                                                              AS [Schema],
            t.name                                                              AS [TableName],
            c.column_id                                                         AS [ColumnOrder],
            c.name                                                              AS [ColumnName],
            ty.name                                                             AS [SqlDataType],
            CASE
                WHEN c.max_length = -1                          THEN 'MAX'
                WHEN ty.name IN ('nchar','nvarchar','ntext')    THEN CAST(c.max_length / 2 AS VARCHAR(10))
                ELSE                                                 CAST(c.max_length     AS VARCHAR(10))
            END                                                                 AS [MaxLength],
            c.is_nullable                                                       AS [IsNullable],
            CAST(ISNULL(epDescription.value,       N'') AS NVARCHAR(MAX))      AS [Description],
            CAST(ISNULL(epDataType.value,          N'') AS NVARCHAR(MAX))      AS [DataType],
            CAST(ISNULL(epObfuscation.value,       N'') AS NVARCHAR(MAX))      AS [Obfuscation],
            CAST(ISNULL(epObfuscationScript.value, N'') AS NVARCHAR(MAX))      AS [ObfuscationScript],
            CASE WHEN epDescription.value   IS NULL THEN 1 ELSE 0 END          AS [MissingDescription],
            CASE WHEN epDataType.value      IS NULL THEN 1 ELSE 0 END          AS [MissingDataType],
            CASE WHEN epObfuscation.value   IS NULL THEN 1 ELSE 0 END          AS [MissingObfuscation]
        FROM
            sys.columns c
            INNER JOIN sys.tables t
                ON c.object_id = t.object_id
            INNER JOIN sys.schemas s
                ON t.schema_id = s.schema_id
            INNER JOIN sys.types ty
                ON c.user_type_id = ty.user_type_id
            LEFT JOIN sys.extended_properties epDescription
                ON  epDescription.major_id  = c.object_id
                AND epDescription.minor_id  = c.column_id
                AND epDescription.name      = 'MS_Description'
            LEFT JOIN sys.extended_properties epDataType
                ON  epDataType.major_id     = c.object_id
                AND epDataType.minor_id     = c.column_id
                AND epDataType.name         = 'Datatype'
            LEFT JOIN sys.extended_properties epObfuscation
                ON  epObfuscation.major_id  = c.object_id
                AND epObfuscation.minor_id  = c.column_id
                AND epObfuscation.name      = 'Obfuscation'
            LEFT JOIN sys.extended_properties epObfuscationScript
                ON  epObfuscationScript.major_id  = c.object_id
                AND epObfuscationScript.minor_id  = c.column_id
                AND epObfuscationScript.name      = 'ObfuscationScript'
        WHERE
            t.name NOT IN ('sysdiagrams')
            AND (@Schema    IS NULL OR s.name = @Schema)
            AND (@TableName IS NULL OR t.name LIKE '%' + @TableName + '%')
            AND (
                    @OnlyMissing = 0
                OR  epDescription.value IS NULL
                OR  epDataType.value    IS NULL
                OR  epObfuscation.value IS NULL
            )
        ORDER BY
            s.name,
            t.name,
            c.column_id;
        """;
}