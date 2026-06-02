using System.Security.Cryptography;
using cupid_pubsub.Contracts;
using cupid_pubsub.Hubs;
using cupid_pubsub.Registry;
using Microsoft.AspNetCore.SignalR;

namespace cupid_pubsub.Services;

public sealed class CupidHostedService(
    IPersonRegistry registry,
    IHubContext<CupidHub> hubContext,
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
                await SendLettersOnce(stoppingToken);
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

    private async Task SendLettersOnce(CancellationToken ct)
    {
        var people = registry.Snapshot();
        if (people.Count < 2)
            return;

        foreach (var to in people)
        {
            var best = FindBestSenderForRecipient(to, people);
            if (best is null)
                continue;

            var (from, score) = best.Value;

            var letter = new LoveLetterDto(
                LetterId: Guid.NewGuid().ToString("N"),
                FromUsername: from.Profile.Username,
                FromCity: from.Profile.City,
                FromAge: from.Profile.Age,
                FromPhoneNumber: from.Profile.PhoneNumber,
                ToUsername: to.Profile.Username,
                MessageVariant: RandomNumberGenerator.GetInt32(1, 4),
                CreatedAtUtc: DateTime.UtcNow
            );

            try
            {
                await hubContext.Clients
                    .Client(to.ConnectionId)
                    .SendAsync("ReceiveLetter", letter, ct);

                logger.LogDebug(
                    "Sent letter {LetterId} from {From} -> {To} (score={Score}).",
                    letter.LetterId,
                    letter.FromUsername,
                    letter.ToUsername,
                    score
                );
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(
                    ex,
                    "Failed sending letter {LetterId} to {To} (connectionId={ConnectionId}).",
                    letter.LetterId,
                    to.Profile.Username,
                    to.ConnectionId
                );
            }
        }
    }

    private static (PersonConnection from, int score)? FindBestSenderForRecipient(
        PersonConnection to,
        IReadOnlyList<PersonConnection> people
    )
    {
        PersonConnection? bestFrom = null;
        var bestScore = int.MinValue;

        foreach (var from in people)
        {
            if (ReferenceEquals(from, to))
                continue;

            if (string.Equals(from.Profile.Username, to.Profile.Username, StringComparison.OrdinalIgnoreCase))
                continue;

            var score = Score(from.Profile, to.Profile);
            if (score > bestScore)
            {
                bestScore = score;
                bestFrom = from;
            }
        }

        return bestFrom is null ? null : (bestFrom, bestScore);
    }

    private static int Score(PersonProfile from, PersonProfile to)
    {
        var score = 0;

        if (string.Equals(from.City, to.City, StringComparison.OrdinalIgnoreCase))
            score += 30;

        if (Math.Abs(from.Age - to.Age) <= 2)
            score += 20;

        score += RandomNumberGenerator.GetInt32(0, 101);
        return score;
    }
}

