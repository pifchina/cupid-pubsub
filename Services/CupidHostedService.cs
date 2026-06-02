using cupid_pubsub.Registry;

namespace cupid_pubsub.Services;

public sealed class CupidHostedService(
    ICupidLetterSender sender,
    ILogger<CupidHostedService> logger
) : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("CupidHostedService started. Interval: {Interval}.", TickInterval);

        try
        {
            using var timer = new PeriodicTimer(TickInterval);

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await sender.SendLettersOnce(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // normal shutdown
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "CupidHostedService crashed.");
        }
        finally
        {
            logger.LogInformation("CupidHostedService stopped.");
        }
    }
}

