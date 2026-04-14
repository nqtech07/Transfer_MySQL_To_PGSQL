using Transfer_MySQL_To_PGSQL.Interface;
using Dapper;
using Npgsql;
using Transfer_MySQL_To_PGSQL.Model;

namespace Transfer_MySQL_To_PGSQL.Service;

public class pgservice:Ipgsqlservice
{
    private readonly IConfiguration _config;

    public pgservice(IConfiguration config)
    {
        _config = config;
    }

    public async Task EnsureDatabaseAsync()
    {
        var connStr = _config.GetConnectionString("pgsql");
        var builder = new NpgsqlConnectionStringBuilder(connStr);

        var dbName = builder.Database;
        builder.Database = "postgres";

        using var conn = new NpgsqlConnection(builder.ToString());
        await conn.OpenAsync();

        var exists = await conn.ExecuteScalarAsync<int>(
            $"SELECT COUNT(1) FROM pg_database WHERE datname = '{dbName}'");

        if (exists == 0)
        {
            await conn.ExecuteAsync($"CREATE DATABASE \"{dbName}\"");
        }
    }
    

    public async Task CreateTableAsync(string tableName, IEnumerable<ColumnSchemaModel> columns)
    {
        try
        {

      
        using var conn = new NpgsqlConnection(_config.GetConnectionString("pgsql"));
        await conn.OpenAsync();
        
        var columnList = columns?.ToList() ?? new List<ColumnSchemaModel>();

        if (!columnList.Any())
            throw new Exception($"No columns found for table {tableName}");

        Console.WriteLine($"Schema count for {tableName}: {columnList.Count}");

        var columnDefs = columnList
            .Where(c => !string.IsNullOrWhiteSpace(c.ColumnName))
            .Select(c =>
                $"{QuoteIdentifier(c.ColumnName)} {MapType(c.DataType?.ToLower())}")
            .ToList();

        if (!columnDefs.Any())
            throw new Exception($"No valid column definitions for table {tableName}");

    var sql = $@"
CREATE TABLE IF NOT EXISTS {QuoteIdentifier(tableName)} (
    {string.Join(",\n    ", columnDefs)}
);";

      
        Console.WriteLine(sql);
     

        await conn.ExecuteAsync(sql);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message.ToString());
            throw ex;
        }
    }

     public async Task InsertDataAsync(string tableName, List<IDictionary<string, object>> rows)
    {
        try
        {
            using var conn = new NpgsqlConnection(_config.GetConnectionString("pgsql"));
            await conn.OpenAsync();

            if (!rows.Any())
            {
                Console.WriteLine($"⚠️ No data for {tableName}");
                return;
            }

            var columns = rows.First().Keys.ToList();
            var columnNames = string.Join(", ", columns.Select(QuoteIdentifier));

            const int batchSize = 1000;

            for (int batchStart = 0; batchStart < rows.Count; batchStart += batchSize)
            {
                var batch = rows.Skip(batchStart).Take(batchSize).ToList();

                var valuesList = new List<string>();
                var parameters = new DynamicParameters();

                for (int i = 0; i < batch.Count; i++)
                {
                    var row = batch[i];
                    var paramNames = new List<string>();

                    foreach (var col in columns)
                    {
                        var paramName = $"@p_{col}_{i}";
                        paramNames.Add(paramName);

                        row.TryGetValue(col, out var value);
                        parameters.Add(paramName, NormalizeValue(value));
                    }

                    valuesList.Add($"({string.Join(", ", paramNames)})");
                }

                var sql = $@"
INSERT INTO {QuoteIdentifier(tableName)} ({columnNames})
VALUES {string.Join(",\n", valuesList)}
ON CONFLICT DO NOTHING;";

                Console.WriteLine($"🚀 Inserting batch ({batch.Count}) into {tableName}");

                await conn.ExecuteAsync(sql, parameters);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine((ex.Message.ToString()));
            throw ex;
        }
    }

    // 🔹 Helpers

    private static string QuoteIdentifier(string name)
    {
        return $"\"{name.Replace("\"", "\"\"")}\"";
    }

    private static object NormalizeValue(object value)
    {
        if (value == null) return DBNull.Value;

        return value switch
        {
            string s when s.Equals("true", StringComparison.OrdinalIgnoreCase) => true,
            string s when s.Equals("false", StringComparison.OrdinalIgnoreCase) => false,
            string s when DateTime.TryParse(s, out var dt) => dt,
            _ => value
        };
    }

    private static string MapType(string mysqlType)
    {
        return mysqlType?.ToLower() switch
        {
            "int" or "integer" => "INTEGER",
            "bigint" => "BIGINT",
            "smallint" => "SMALLINT",
            "tinyint" => "BOOLEAN",
            "decimal" or "numeric" => "NUMERIC",
            "float" => "REAL",
            "double" => "DOUBLE PRECISION",
            "datetime" or "timestamp" => "TIMESTAMP",
            "date" => "DATE",
            "text" => "TEXT",
            "varchar" or "char" => "TEXT",
            _ => "TEXT"
        };
    }
}