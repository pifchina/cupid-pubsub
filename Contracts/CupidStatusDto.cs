namespace cupid_pubsub.Contracts;

public sealed record CupidStatusDto(
    int OnlinePeople,
    DateTime ServerTimeUtc
);

