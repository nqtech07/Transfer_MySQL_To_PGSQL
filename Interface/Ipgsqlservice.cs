using Transfer_MySQL_To_PGSQL.Model;

namespace Transfer_MySQL_To_PGSQL.Interface;

public interface Ipgsqlservice
{
    Task EnsureDatabaseAsync();
    Task CreateTableAsync(string tableName, IEnumerable<ColumnSchemaModel> columns);
    Task InsertDataAsync(string tableName, List<IDictionary<string, object>> rows);
}