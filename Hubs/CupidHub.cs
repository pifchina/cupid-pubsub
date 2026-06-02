using cupid_pubsub.Contracts;
using cupid_pubsub.Registry;
using Microsoft.AspNetCore.SignalR;

namespace cupid_pubsub.Hubs;

public sealed class CupidHub(IPersonRegistry registry) : Hub
{
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        registry.TryRemoveByConnectionId(Context.ConnectionId, out _);
        return base.OnDisconnectedAsync(exception);
    }

    public Task InitSinglePerson(PersonRegistrationDto dto)
    {
        try
        {
            var result = registry.RegisterOrUpdate(Context.ConnectionId, dto);
            if (result == PersonRegistrationResult.UsernameTaken)
                throw new HubException($"Username '{dto.Username}' is already taken.");

            return Task.CompletedTask;
        }
        catch (ArgumentException ex)
        {
            throw new HubException(ex.Message);
        }
    }
}

