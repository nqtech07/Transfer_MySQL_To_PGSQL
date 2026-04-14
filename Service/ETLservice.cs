using Transfer_MySQL_To_PGSQL.Interface;

namespace Transfer_MySQL_To_PGSQL.Service;

public class ETLservice:IETLservice
{   
    private readonly IConfiguration _configuration;
    private readonly Imysqlservice _mysqlservice;
    private readonly Ipgsqlservice _pgsqlservice;

    public ETLservice(Imysqlservice mysqlservice,Ipgsqlservice pgsqlservice ,IConfiguration configuration)
    {
        _mysqlservice = mysqlservice;
        _pgsqlservice = pgsqlservice;
        _configuration = configuration;
    }

    public async Task RunAsync()
    {
              Console.WriteLine($"ETL Started at: {DateTime.Now}");

        try
        {
            // Step 1: Ensure DB exists
            await _pgsqlservice.EnsureDatabaseAsync();

            // Step 2: Get tables
            var tables = (await _mysqlservice.GetTablesAsync()).ToList();

            if (!tables.Any())
            {
                Console.WriteLine("⚠️ No tables found in MySQL.");
                return;
            }

            Console.WriteLine($"Total Tables: {tables.Count}");

            // Step 3: Process each table
            foreach (var table in tables)
            {
                try
                {
                    Console.WriteLine($"\n--- Processing {table} ---");

                    var schema = await _mysqlservice.GetTableSchemaAsync(table);
                    if (!schema.Any())
                    {
                        Console.WriteLine("⚠️ No schema found");
                        continue;
                    }

                    await _pgsqlservice.CreateTableAsync(table, schema);

                    var data = await _mysqlservice.GetTableDataAsync(table);
                    if (!data.Any())
                    {
                        Console.WriteLine("⚠️ No data");
                        continue;
                    }

                    await _pgsqlservice.InsertDataAsync(table, data);

                    Console.WriteLine($"✔ Done: {table}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ Error in {table}: {ex.Message}");
                }
            }

            Console.WriteLine("\n✅ ETL Completed Successfully.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔥 ETL Failed: {ex.Message}");
        }
    }
}