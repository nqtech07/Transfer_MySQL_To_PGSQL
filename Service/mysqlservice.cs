using Transfer_MySQL_To_PGSQL.Interface;
using Transfer_MySQL_To_PGSQL.Model;
using Dapper;
using MySqlConnector;

namespace Transfer_MySQL_To_PGSQL.Service;

public class mysqlservice:Imysqlservice
{
    private readonly IConfiguration _config;

    public mysqlservice(IConfiguration config)
    {
        _config = config;
    }

    public async Task<IEnumerable<string>> GetTablesAsync()
    {
        using var conn = new MySqlConnection(_config.GetConnectionString("mysql"));

        return await conn.QueryAsync<string>(@"
            SELECT table_name 
            FROM information_schema.tables 
            WHERE table_schema = DATABASE()");
    }

    public async Task<List<ColumnSchemaModel>> GetTableSchemaAsync(string tableName)
    {
        using var conn = new MySqlConnection(_config.GetConnectionString("mysql"));

        var result = await conn.QueryAsync<ColumnSchemaModel>(@"
        SELECT 
            column_name AS ColumnName,
            data_type AS DataType
        FROM information_schema.columns
        WHERE table_schema = DATABASE()
        AND table_name = @table",
            new { table = tableName });

        return result.ToList();
    }

    public async Task<List<IDictionary<string, object?>>> GetTableDataAsync(string tableName)
    {
        using var conn = new MySqlConnection(_config.GetConnectionString("mysql"));

        var safeTable = $"`{tableName.Replace("`", "``")}`";

        var result = await conn.QueryAsync($"SELECT * FROM {safeTable}");

        return result
            .Select(row => (IDictionary<string, object>)row)
            .Select(dict => dict.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value is DBNull ? null : kvp.Value))
            .Cast<IDictionary<string, object?>>()
            .ToList();
    }
}