using System.Collections.Concurrent;
using cupid_pubsub.Contracts;

namespace cupid_pubsub.Registry;

public sealed class PersonRegistry : IPersonRegistry
{
    private readonly object _gate = new();

    private readonly ConcurrentDictionary<string, PersonConnection> _byConnectionId = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _connectionIdByUsername = new(StringComparer.OrdinalIgnoreCase);

    public PersonRegistrationResult RegisterOrUpdate(string connectionId, PersonRegistrationDto dto)
    {
        if (string.IsNullOrWhiteSpace(connectionId))
            throw new ArgumentException("ConnectionId must be provided.", nameof(connectionId));

        Validate(dto);

        lock (_gate)
        {
            if (_connectionIdByUsername.TryGetValue(dto.Username, out var existingConnectionId) &&
                !StringComparer.Ordinal.Equals(existingConnectionId, connectionId))
            {
                return PersonRegistrationResult.UsernameTaken;
            }

            if (_byConnectionId.TryGetValue(connectionId, out var existingConnection))
            {
                if (!string.Equals(existingConnection.Profile.Username, dto.Username, StringComparison.OrdinalIgnoreCase))
                {
                    _connectionIdByUsername.TryRemove(existingConnection.Profile.Username, out _);
                }
            }

            var profile = new PersonProfile(dto.Username, dto.City, dto.Age, dto.PhoneNumber);
            var connection = new PersonConnection(connectionId, profile);

            _byConnectionId[connectionId] = connection;
            _connectionIdByUsername[dto.Username] = connectionId;

            return PersonRegistrationResult.Registered;
        }
    }

    public bool TryRemoveByConnectionId(string connectionId, out PersonConnection? removed)
    {
        if (string.IsNullOrWhiteSpace(connectionId))
        {
            removed = null;
            return false;
        }

        lock (_gate)
        {
            if (!_byConnectionId.TryRemove(connectionId, out var removedConnection))
            {
                removed = null;
                return false;
            }

            _connectionIdByUsername.TryRemove(removedConnection.Profile.Username, out _);
            removed = removedConnection;
            return true;
        }
    }

    public IReadOnlyList<PersonConnection> Snapshot()
    {
        return _byConnectionId.Values.ToArray();
    }

    public bool TryGetByConnectionId(string connectionId, out PersonConnection? connection)
    {
        if (_byConnectionId.TryGetValue(connectionId, out var found))
        {
            connection = found;
            return true;
        }

        connection = null;
        return false;
    }

    private static void Validate(PersonRegistrationDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username))
            throw new ArgumentException("Username must not be empty.", nameof(dto));
        if (string.IsNullOrWhiteSpace(dto.City))
            throw new ArgumentException("City must not be empty.", nameof(dto));
        if (dto.Age < 0)
            throw new ArgumentException("Age must be non-negative.", nameof(dto));
        if (string.IsNullOrWhiteSpace(dto.PhoneNumber))
            throw new ArgumentException("Phone number must not be empty.", nameof(dto));
        if (!dto.PhoneNumber.All(char.IsDigit))
            throw new ArgumentException("Phone number must contain only digits.", nameof(dto));
    }
}

