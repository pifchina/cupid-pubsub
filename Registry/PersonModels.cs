namespace cupid_pubsub.Registry;

public sealed record PersonProfile(
    string Username,
    string City,
    int Age,
    string PhoneNumber
);

public sealed record PersonConnection(
    string ConnectionId,
    PersonProfile Profile
);

