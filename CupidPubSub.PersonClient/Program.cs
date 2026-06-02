using System.Collections.Concurrent;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using cupid_pubsub.Contracts;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

static string GetHubUrl(string[] args)
{
    var fromArgs = args.FirstOrDefault(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                                           a.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
    if (!string.IsNullOrWhiteSpace(fromArgs))
        return fromArgs.TrimEnd('/');

    var fromEnv = Environment.GetEnvironmentVariable("CUPID_HUB_URL");
    if (!string.IsNullOrWhiteSpace(fromEnv))
        return fromEnv.TrimEnd('/');

    return "https://localhost:7000/cupidHub";
}

static string ReadRequired(string prompt)
{
    while (true)
    {
        Console.Write($"{prompt}: ");
        var value = Console.ReadLine();
        if (!string.IsNullOrWhiteSpace(value))
            return value.Trim();
        Console.WriteLine("Value must not be empty.");
    }
}

static int ReadNonNegativeInt(string prompt)
{
    while (true)
    {
        Console.Write($"{prompt}: ");
        var value = Console.ReadLine();

        if (!int.TryParse(value, out var parsed))
        {
            Console.WriteLine("Please enter a whole number.");
            continue;
        }

        if (parsed < 0)
        {
            Console.WriteLine("Number must be non-negative.");
            continue;
        }

        return parsed;
    }
}

static string ReadDigitsOnly(string prompt)
{
    while (true)
    {
        Console.Write($"{prompt}: ");
        var value = Console.ReadLine();
        value = value?.Trim();

        if (string.IsNullOrWhiteSpace(value))
        {
            Console.WriteLine("Value must not be empty.");
            continue;
        }

        if (!value.All(char.IsDigit))
        {
            Console.WriteLine("Please enter digits only.");
            continue;
        }

        return value;
    }
}

static void PrintLetter(LoveLetterDto letter)
{
    Console.WriteLine();
    Console.WriteLine("=== Love Letter ===");
    Console.WriteLine($"From: {letter.FromUsername}");
    Console.WriteLine($"City: {letter.FromCity}");
    Console.WriteLine($"Age:  {letter.FromAge}");

    if (letter.MessageVariant != 3)
    {
        Console.WriteLine($"Phone: {letter.FromPhoneNumber}");
    }

    Console.WriteLine();
    Console.WriteLine(letter.MessageVariant switch
    {
        1 => $"Dear {letter.ToUsername}, I'm happy to see you",
        2 => $"Hey {letter.ToUsername}, I want to meet you.",
        3 => $"Hi {letter.ToUsername}, I'm not interested in meeting you.",
        _ => $"Hi {letter.ToUsername}, You have a new admirer."
    });
    Console.WriteLine();
    Console.WriteLine("Press Enter to confirm receipt (or type /block <username>).");
}

var hubUrl = GetHubUrl(args);
Console.WriteLine($"Hub URL: {hubUrl}");
Console.WriteLine("Tip: you can pass a hub URL as the first argument, or set CUPID_HUB_URL.");
Console.WriteLine();

var username = ReadRequired("Username");
var city = ReadRequired("City");
var age = ReadNonNegativeInt("Age");
var phoneNumber = ReadDigitsOnly("Phone number");

var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var pending = new ConcurrentQueue<LoveLetterDto>();
var gate = new object();
var awaitingAck = false;

bool TryShowNextLetter()
{
    lock (gate)
    {
        if (awaitingAck)
            return false;

        while (pending.TryDequeue(out var next))
        {
            if (blocked.Contains(next.FromUsername))
                continue;

            awaitingAck = true;
            PrintLetter(next);
            return true;
        }
    }

    return false;
}

var connection = new HubConnectionBuilder()
    .WithUrl(hubUrl, options =>
    {
        options.HttpMessageHandlerFactory = handler =>
        {
            if (handler is HttpClientHandler h)
            {
                h.ServerCertificateCustomValidationCallback = (HttpRequestMessage _, X509Certificate2? __, X509Chain? ___, SslPolicyErrors ____) =>
                {
                    // For local dev with https://localhost:7000
                    return true;
                };
            }

            return handler;
        };
    })
    .WithAutomaticReconnect()
    .Build();

connection.On<LoveLetterDto>("ReceiveLetter", letter =>
{
    pending.Enqueue(letter);
    TryShowNextLetter();
});

connection.Reconnecting += error =>
{
    Console.WriteLine();
    Console.WriteLine($"Reconnecting... ({error?.Message ?? "unknown error"})");
    return Task.CompletedTask;
};

connection.Reconnected += _ =>
{
    Console.WriteLine();
    Console.WriteLine("Reconnected.");
    return Task.CompletedTask;
};

connection.Closed += error =>
{
    Console.WriteLine();
    Console.WriteLine($"Connection closed. ({error?.Message ?? "no error info"})");
    return Task.CompletedTask;
};

try
{
    await connection.StartAsync();
    Console.WriteLine("Connected.");

    await connection.InvokeAsync("InitSinglePerson", new PersonRegistrationDto(
        Username: username,
        City: city,
        Age: age,
        PhoneNumber: phoneNumber
    ));
    Console.WriteLine("Registered. Waiting for letters...");
    Console.WriteLine("Commands: /block <username>, /blocked, /quit");
    Console.WriteLine();
}
catch (HubException hex)
{
    Console.WriteLine($"Registration failed: {hex.Message}");
    return;
}
catch (Exception ex)
{
    Console.WriteLine($"Failed to connect/register: {ex.Message}");
    return;
}

TryShowNextLetter();

while (true)
{
    var line = Console.ReadLine();
    line ??= "";
    line = line.Trim();

    if (line.Equals("/quit", StringComparison.OrdinalIgnoreCase) ||
        line.Equals("/exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (line.StartsWith("/block ", StringComparison.OrdinalIgnoreCase))
    {
        var toBlock = line["/block ".Length..].Trim();
        if (string.IsNullOrWhiteSpace(toBlock))
        {
            Console.WriteLine("Usage: /block <username>");
            continue;
        }

        blocked.Add(toBlock);
        Console.WriteLine($"Blocked '{toBlock}'.");
        continue;
    }

    if (line.Equals("/blocked", StringComparison.OrdinalIgnoreCase))
    {
        if (blocked.Count == 0)
        {
            Console.WriteLine("(no blocked users)");
        }
        else
        {
            Console.WriteLine("Blocked users:");
            foreach (var u in blocked.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                Console.WriteLine($"- {u}");
        }

        continue;
    }

    // Acknowledgement gating: empty line confirms the currently displayed letter
    if (line.Length == 0)
    {
        var hadLetterToAck = false;
        lock (gate)
        {
            if (awaitingAck)
            {
                awaitingAck = false;
                hadLetterToAck = true;
            }
            else
            {
                continue;
            }
        }

        if (hadLetterToAck)
        {
            Console.WriteLine("Accepted: previous letter confirmed.");
        }

        if (!TryShowNextLetter())
        {
            Console.WriteLine("(No new letters right now.)");
        }
        continue;
    }

    if (awaitingAck)
    {
        Console.WriteLine("Please confirm the current letter (press Enter), or type /block <username>.");
        continue;
    }

    Console.WriteLine("Unknown command. Commands: /block <username>, /blocked, /quit");
}

try
{
    await connection.StopAsync();
}
catch
{
    // ignore
}
