# cupid-pubsub

Simple **publish/subscribe** demo built with **ASP.NET Core + SignalR**: connected “people” register a profile, and a background service periodically picks a best-match sender for each recipient and pushes a “love letter” event to that recipient over SignalR.

## Summary

- **Server**: ASP.NET Core Web app hosting a SignalR hub at `/cupidHub` and Swagger UI at `/swagger`.
- **Client**: Console app (`CupidPubSub.PersonClient`) that connects to the hub, registers a user, and prints incoming letters (`ReceiveLetter`).
- **Matching**: Runs every minute (hosted background service) and scores candidates by same city, similar age, plus random factor.

## Technologies used

- **.NET 8** (`net8.0`)
- **ASP.NET Core** (minimal hosting model)
- **SignalR** (real-time pub/sub between server and clients)
- **BackgroundService / Hosted Services** (periodic matching + sending)
- **Swagger / OpenAPI** via `Swashbuckle.AspNetCore`

## Projects

- **`cupid-pubsub`**: server project at the repo root (`cupid-pubsub.csproj`)
- **`cupid-pubsub.PersonClient`**: console client (`CupidPubSub.PersonClient/cupid-pubsub.PersonClient.csproj`)
- **`cupid-pubsub.CupidClient`**: console “cupid” client (`CupidPubSub.CupidClient/cupid-pubsub.CupidClient.csproj`)

## Run instructions

### Prerequisites

- **.NET SDK 8.x**

### 1) Run the server

From the repo root:

```bash
dotnet restore
dotnet run --project .\cupid-pubsub.csproj
```

Defaults (Development):
- Swagger UI: `https://localhost:7000/swagger` (also `http://localhost:5190/swagger`)
- SignalR hub: `https://localhost:7000/cupidHub` (also `http://localhost:5190/cupidHub`)

### 2) Run one (or more) clients

In a new terminal, run the console client and follow the prompts (Username/City/Age/Phone number).

```bash
dotnet run --project .\CupidPubSub.PersonClient\cupid-pubsub.PersonClient.csproj
```

Run **at least 2 clients** (with different usernames) to start receiving letters.

### 3) Point the client to a different hub URL (optional)

You can pass the hub URL as an argument:

```bash
dotnet run --project .\CupidPubSub.PersonClient\cupid-pubsub.PersonClient.csproj -- https://localhost:7000/cupidHub
```

### 4) Start the Cupid client (optional)

```bash
dotnet run --project .\CupidPubSub.CupidClient\cupid-pubsub.CupidClient.csproj
```

This client supports `status` (online people) and `send` (trigger one immediate send-now tick).

## Client commands

While running, the client supports:

- **`/block <username>`**: ignore future letters from a specific sender
- **`/blocked`**: list blocked users
- **`/quit`**: exit

When a letter is shown, press **Enter** to confirm receipt and show the next queued letter (if any).

