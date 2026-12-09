using Microsoft.Data.SqlClient;

namespace StudySpace.Services;

public class DatabaseKeepAlive : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(3);
    private const int WarmUpAttempts = 5;

    private readonly string _connectionString;
    private readonly ILogger<DatabaseKeepAlive> _logger;

    public DatabaseKeepAlive(IConfiguration configuration, ILogger<DatabaseKeepAlive> logger)
    {
        _connectionString = configuration.GetConnectionString("StudySpaceDB") ?? string.Empty;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            _logger.LogWarning("No StudySpaceDB connection string: the database keep-alive is disabled.");
            return;
        }

        // localdb has no service and goes to sleep when idle, so poke it or the first page after a break times out
        await WarmUpAsync(stoppingToken);

        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested
               && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PingAsync(stoppingToken);
        }
    }

    private async Task WarmUpAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 1; attempt <= WarmUpAttempts && !stoppingToken.IsCancellationRequested; attempt++)
        {
            if (await PingAsync(stoppingToken))
            {
                _logger.LogInformation("StudySpaceDB is awake (warm-up attempt {Attempt}).", attempt);
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
        }

        _logger.LogWarning("StudySpaceDB did not answer during warm-up. " +
                           "Start the instance with 'sqllocaldb start MSSQLLocalDB' and reload the page.");
    }

    private async Task<bool> PingAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(stoppingToken);
            await using var command = new SqlCommand("SELECT 1;", connection);
            await command.ExecuteScalarAsync(stoppingToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug("StudySpaceDB warm-up attempt failed: {Message}", ex.Message);
            return false;
        }
    }
}
