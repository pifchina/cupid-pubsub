namespace cupid_pubsub.Contracts;

public sealed record PersonRegistrationDto(
    string Username,
    string City,
    int Age,
    string PhoneNumber
);

