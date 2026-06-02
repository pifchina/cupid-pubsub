namespace cupid_pubsub.Contracts;

public sealed record LoveLetterDto(
    string LetterId,
    string FromUsername,
    string FromCity,
    int FromAge,
    string? FromPhoneNumber,
    string ToUsername,
    int MessageVariant,
    DateTime CreatedAtUtc
);

