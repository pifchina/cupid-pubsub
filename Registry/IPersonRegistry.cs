using cupid_pubsub.Contracts;

namespace cupid_pubsub.Registry;

public enum PersonRegistrationResult
{
    Registered,
    UsernameTaken
}

public interface IPersonRegistry
{
    PersonRegistrationResult RegisterOrUpdate(string connectionId, PersonRegistrationDto dto);
    bool TryRemoveByConnectionId(string connectionId, out PersonConnection? removed);
    IReadOnlyList<PersonConnection> Snapshot();
    bool TryGetByConnectionId(string connectionId, out PersonConnection? connection);
}

