using Transfer_MySQL_To_PGSQL.Model;
namespace Transfer_MySQL_To_PGSQL.Interface;


public interface Imysqlservice
{
    Task<IEnumerable<string>> GetTablesAsync();
    Task<List<ColumnSchemaModel>> GetTableSchemaAsync(string tableName);
    Task<List<IDictionary<string, object>>> GetTableDataAsync(string tableName);
}