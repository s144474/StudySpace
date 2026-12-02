using Microsoft.Data.SqlClient;

namespace StudySpace.Services;

/// <summary>
/// LocalDB has no Windows service: the instance runs on demand and shuts itself down after a few
/// idle minutes. The next connection then has to start it again, which can take longer than the
/// default 15 second connect timeout — that is exactly when a page shows
/// "Cannot create an automatic instance" (LocalDB error 50).
///
/// This background service keeps the instance awake: it opens one cheap connection when the
/// application starts (with a few retries, because the first start after a reboot or an upgrade is
/// the slowest) and then every three minutes while the application is running. The instance is
/// therefore already running before the first visitor opens a page.
/// </summary>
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

        await WarmUpAsync(stoppingToken);

        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested
               && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PingAsync(stoppingToken);
        }
    }

    /// <summary>First attempt happens immediately, then retries while LocalDB finishes starting.</summary>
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

    /// <summary>One connection + SELECT 1; opening it also starts a stopped LocalDB instance.</summary>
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
            // message only: a full stack trace every few minutes would flood the log
            _logger.LogDebug("StudySpaceDB warm-up attempt failed: {Message}", ex.Message);
            return false;
        }
    }
}
