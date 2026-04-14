using Transfer_MySQL_To_PGSQL.Interface;
using Dapper;
using Npgsql;
using Transfer_MySQL_To_PGSQL.Model;
using System.Text.RegularExpressions;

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

    public async Task InsertDataAsync(string tableName, List<IDictionary<string, object?>> rows)
    {
        using var conn = new NpgsqlConnection(_config.GetConnectionString("pgsql"));
        await conn.OpenAsync();

        if (rows == null || rows.Count == 0)
        {
            Console.WriteLine($"⚠️ No data for {tableName}");
            return;
        }

        var columns = rows.First().Keys.ToList();
        var columnNames = string.Join(", ", columns.Select(QuoteIdentifier));

        Console.WriteLine($"🚀 Starting insert for {tableName} | Rows: {rows.Count}");

        const int batchSize = 100;

        for (int i = 0; i < rows.Count; i += batchSize)
        {
            var batch = rows.Skip(i).Take(batchSize).ToList();

            var sql = $"INSERT INTO {QuoteIdentifier(tableName)} ({columnNames}) VALUES ";

            var valueLines = new List<string>();
            var parameters = new List<NpgsqlParameter>();

            for (int r = 0; r < batch.Count; r++)
            {
                var row = batch[r];
                var paramList = new List<string>();

                for (int c = 0; c < columns.Count; c++)
                {
                    var col = columns[c];
                    var paramName = $"p_{r}_{c}";

                    row.TryGetValue(col, out var value);

                    parameters.Add(new NpgsqlParameter(paramName, NormalizeValue(value) ?? DBNull.Value));

                    paramList.Add("@" + paramName);
                }

                valueLines.Add($"({string.Join(",", paramList)})");
            }

            sql += string.Join(",", valueLines);

            try
            {
                await conn.ExecuteAsync(sql, parameters);
                Console.WriteLine($"✔ Batch inserted: {batch.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Batch failed: {ex.Message}");
                throw;
            }
        }

        Console.WriteLine($"✅ Done table: {tableName}");
    }
    private static string SafeParam(string col, int index)
    {
        var clean = Regex.Replace(col, @"[^a-zA-Z0-9_]", "_");
        return $"p_{clean}_{index}";
    }
    // 🔹 Helpers

    private static string QuoteIdentifier(string name)
    {
        return $"\"{name.Replace("\"", "\"\"")}\"";
    }

    private static object NormalizeValue(object value)
    {
        if (value == null || value == DBNull.Value)
            return DBNull.Value;

        if (value is DateTime || value is bool || value is int || value is long ||
            value is decimal || value is double || value is float)
            return value;

        if (value is string s)
        {
            if (bool.TryParse(s, out var b)) return b;
            if (DateTime.TryParse(s, out var dt)) return dt;
            return s;
        }

        return value;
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