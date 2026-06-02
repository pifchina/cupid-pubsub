namespace cupid_pubsub.Services;

public interface ICupidLetterSender
{
    Task SendLettersOnce(CancellationToken ct);
}

