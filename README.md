# SQL Server Documentation MCP

Servidor MCP (Model Context Protocol) en **.NET 9** que expone dos herramientas para consultar la documentación de tablas y columnas de una base de datos SQL Server a través de **extended properties**.

---

## Estructura del proyecto

```
SQLServer MCP/
├── .env.example                         # Variables de entorno de referencia
├── .vscode/
│   └── mcp.json                         # Configuración del servidor MCP para VS Code
└── SqlServerDocMcp/
    ├── SqlServerDocMcp.csproj
    ├── Program.cs                        # Entry point (Generic Host + transporte stdio)
    ├── SqlConnectionFactory.cs           # Conexión a SQL Server por variables de entorno
    ├── SqlQueries.cs                     # Queries SQL mejoradas
    └── DocumentationTools.cs            # Herramientas MCP expuestas
```

---

## Requisitos

| Requisito | Versión mínima |
|-----------|---------------|
| [.NET SDK](https://dotnet.microsoft.com/download) | 9.0 |
| SQL Server | 2016+ (o Azure SQL) |
| VS Code con soporte MCP | Copilot Chat / extensión MCP |

---

## Configuración

### 1. Variables de entorno

Copia `.env.example` como `.env` en la raíz del workspace y ajusta los valores:

| Variable | Requerida | Descripción | Valor por defecto |
|---|---|---|---|
| `SQL_SERVER` | ✅ | Hostname o IP del servidor SQL Server | `localhost` |
| `SQL_DATABASE` | ✅ | Nombre de la base de datos | — |
| `SQL_PORT` | No | Puerto TCP | `1433` |
| `SQL_TRUSTED_CONNECTION` | No | `true` para usar Windows Auth (Trusted Connection) | `false` |
| `SQL_USER` | No | Usuario SQL Server (ignorado si `SQL_TRUSTED_CONNECTION=true`) | — |
| `SQL_PASSWORD` | No | Contraseña SQL Server (ignorado si `SQL_TRUSTED_CONNECTION=true`) | — |
| `SQL_ENCRYPT` | No | Cifrado TLS de la conexión | `false` |
| `SQL_TRUST_CERT` | No | Confiar en el certificado del servidor sin validación | `true` |
| `SQL_CONNECTION_TIMEOUT` | No | Tiempo de espera de conexión en segundos | `15` |

#### Autenticación: Trusted Connection (Windows Auth)

```env
SQL_TRUSTED_CONNECTION=true
SQL_USER=
SQL_PASSWORD=
```

#### Autenticación: SQL Server Auth

```env
SQL_TRUSTED_CONNECTION=false
SQL_USER=mi_usuario
SQL_PASSWORD=mi_contrasena
```

### 2. Configuración en VS Code (`.vscode/mcp.json`)

Edita el archivo `.vscode/mcp.json` y ajusta las variables según tu entorno:

```jsonc
{
  "servers": {
    "sqlserver-documentation": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "${workspaceFolder}/SqlServerDocMcp/SqlServerDocMcp.csproj", "--no-build"],
      "env": {
        "SQL_SERVER": "mi-servidor",
        "SQL_DATABASE": "MiBaseDeDatos",
        "SQL_TRUSTED_CONNECTION": "true"
      }
    }
  }
}
```

---

## Compilación

```bash
cd SqlServerDocMcp
dotnet build
```

---

## Herramientas expuestas

### `get_tables_documentation`

Retorna la documentación de las tablas de usuario en la base de datos.

#### Parámetros

| Parámetro | Tipo | Descripción | Default |
|---|---|---|---|
| `Schema` | `string?` | Filtro por nombre de esquema (coincidencia exacta, ej. `dbo`) | Todos |
| `TableName` | `string?` | Filtro por nombre de tabla (coincidencia parcial / LIKE) | Todas |
| `OnlyDocumented` | `bool` | Si es `true`, retorna solo tablas con descripción | `false` |

#### Campos retornados

| Campo | Descripción |
|---|---|
| `Schema` | Nombre del esquema |
| `TableName` | Nombre de la tabla |
| `Description` | Valor de la extended property `MS_Description` |
| `HasDescription` | `1` si tiene descripción, `0` si no |

---

### `get_columns_documentation`

Retorna la documentación a nivel de columna de las tablas de usuario.

#### Parámetros

| Parámetro | Tipo | Descripción | Default |
|---|---|---|---|
| `Schema` | `string?` | Filtro por nombre de esquema | Todos |
| `TableName` | `string?` | Filtro por nombre de tabla (parcial) | Todas |
| `OnlyMissing` | `bool` | Si es `true`, retorna solo columnas con documentación incompleta | `false` |

#### Campos retornados

| Campo | Descripción |
|---|---|
| `Schema` | Nombre del esquema |
| `TableName` | Nombre de la tabla |
| `ColumnOrder` | Posición de la columna (`column_id`) |
| `ColumnName` | Nombre de la columna |
| `SqlDataType` | Tipo de dato SQL (`int`, `nvarchar`, etc.) |
| `MaxLength` | Longitud máxima (corregida para `nchar`/`nvarchar`) o `MAX` |
| `IsNullable` | `true` si la columna admite NULL |
| `Description` | Descripción libre (`MS_Description`) |
| `DataType` | Clasificación de dato: `Sensible` \| `Privado` \| `SemiPrivado` \| `Público` |
| `Obfuscation` | Nombre del método de ofuscación aplicado |
| `ObfuscationScript` | Expresión SQL usada para enmascarar el valor |
| `MissingDescription` | `1` si falta descripción |
| `MissingDataType` | `1` si falta clasificación de DataType |
| `MissingObfuscation` | `1` si falta método de ofuscación |

---

## Clasificación de datos (`DataType`)

| Valor | Significado |
|---|---|
| `Sensible` | Dato altamente sensible, requiere ofuscación obligatoria |
| `Privado` | Dato privado del titular, acceso restringido |
| `SemiPrivado` | Dato con restricción parcial |
| `Público` | Dato de libre acceso, sin restricciones |

---

## Ofuscación (`Obfuscation` / `ObfuscationScript`)

- **`Obfuscation`**: nombre del método de ofuscación (p. ej. `Hash`, `Mask`, `Null`).
- **`ObfuscationScript`**: expresión SQL que se aplica a la columna para enmascarar su valor (p. ej. `HASHBYTES('SHA2_256', CAST(columna AS NVARCHAR(MAX)))`).

Usar `get_columns_documentation` con `OnlyMissing=true` para identificar rápidamente columnas `Sensible` o `Privado` que aún no tienen script de ofuscación definido.

---

## Extended properties utilizadas

| Nombre | Nivel | Descripción |
|---|---|---|
| `MS_Description` | Tabla y Columna | Descripción libre del objeto |
| `Datatype` | Columna | Clasificación de privacidad del dato |
| `Obfuscation` | Columna | Método de ofuscación |
| `ObfuscationScript` | Columna | Script SQL de ofuscación |

Para agregar o actualizar una extended property en SQL Server:

```sql
-- Agregar descripcion a una tabla
EXEC sys.sp_addextendedproperty
    @name  = N'MS_Description',
    @value = N'Tabla de clientes del sistema',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE',  @level1name = N'Clientes';

-- Agregar clasificacion a una columna
EXEC sys.sp_addextendedproperty
    @name  = N'Datatype',
    @value = N'Sensible',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE',  @level1name = N'Clientes',
    @level2type = N'COLUMN', @level2name = N'NumeroDocumento';

-- Actualizar un valor existente
EXEC sys.sp_updateextendedproperty
    @name  = N'Datatype',
    @value = N'Privado',
    @level0type = N'SCHEMA', @level0name = N'dbo',
    @level1type = N'TABLE',  @level1name = N'Clientes',
    @level2type = N'COLUMN', @level2name = N'NumeroDocumento';
```
