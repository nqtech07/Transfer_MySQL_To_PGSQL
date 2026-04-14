using Transfer_MySQL_To_PGSQL.Interface;

namespace Transfer_MySQL_To_PGSQL;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IETLservice _ietLservice;  

    public Worker(ILogger<Worker> logger,IETLservice  ietLservice)
    {
        _logger = logger;
        _ietLservice = ietLservice;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // while (!stoppingToken.IsCancellationRequested)
        // {
        //     if (_logger.IsEnabled(LogLevel.Information))
        //     {
        //         _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
        //     }
        //     await Task.Delay(1000, stoppingToken);
        // }
        
        //5hrs logic 
        // while (!stoppingToken.IsCancellationRequested)
        // {
        //     await _ietLservice.RunAsync();
        //
        //     await Task.Delay(TimeSpan.FromHours(5), stoppingToken);
        // }
        
        try
        {
            _logger.LogInformation("ETL Started at: {time}", DateTimeOffset.Now);

            await _ietLservice.RunAsync();

            _logger.LogInformation("ETL Finished at: {time}", DateTimeOffset.Now);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ETL Failed");
        }
        
    }
}
