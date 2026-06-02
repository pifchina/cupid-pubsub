using System.Net.Http.Json;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using cupid_pubsub.Contracts;

static string GetServerUrl(string[] args)
{
    var fromArgs = args.FirstOrDefault(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                                           a.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
    if (!string.IsNullOrWhiteSpace(fromArgs))
        return fromArgs.TrimEnd('/');

    var fromEnv = Environment.GetEnvironmentVariable("CUPID_SERVER_URL");
    if (!string.IsNullOrWhiteSpace(fromEnv))
        return fromEnv.TrimEnd('/');

    return "https://localhost:7000";
}

static void PrintHelp()
{
    Console.WriteLine("Commands:");
    Console.WriteLine("  status   - show server status (online people)");
    Console.WriteLine("  send     - trigger cupid send-now (one tick)");
    Console.WriteLine("  help     - show this help");
    Console.WriteLine("  quit     - exit");
}

var serverUrl = GetServerUrl(args);
Console.WriteLine($"Server URL: {serverUrl}");
Console.WriteLine("Tip: pass a server URL as the first argument, or set CUPID_SERVER_URL.");
Console.WriteLine();

using var handler = new HttpClientHandler();
handler.ServerCertificateCustomValidationCallback = (HttpRequestMessage _, X509Certificate2? __, X509Chain? ___, SslPolicyErrors ____) =>
{
    // For local dev with https://localhost:7000
    return true;
};

using var http = new HttpClient(handler)
{
    BaseAddress = new Uri(serverUrl.TrimEnd('/') + "/")
};

PrintHelp();
Console.WriteLine();

while (true)
{
    Console.Write("> ");
    var line = Console.ReadLine() ?? "";
    line = line.Trim();

    if (line.Length == 0)
        continue;

    if (line.Equals("quit", StringComparison.OrdinalIgnoreCase) ||
        line.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        break;
    }

    if (line.Equals("help", StringComparison.OrdinalIgnoreCase))
    {
        PrintHelp();
        continue;
    }

    if (line.Equals("status", StringComparison.OrdinalIgnoreCase))
    {
        try
        {
            var status = await http.GetFromJsonAsync<CupidStatusDto>("cupid/status");
            if (status is null)
            {
                Console.WriteLine("Failed reading status (empty response).");
                continue;
            }

            Console.WriteLine($"Online people: {status.OnlinePeople}");
            Console.WriteLine($"Server time (UTC): {status.ServerTimeUtc:O}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Status failed: {ex.Message}");
        }

        continue;
    }

    if (line.Equals("send", StringComparison.OrdinalIgnoreCase) ||
        line.Equals("send-now", StringComparison.OrdinalIgnoreCase) ||
        line.Equals("sendnow", StringComparison.OrdinalIgnoreCase))
    {
        try
        {
            using var response = await http.PostAsync("cupid/send-now", content: null);
            if ((int)response.StatusCode >= 200 && (int)response.StatusCode <= 299)
            {
                Console.WriteLine($"Triggered send-now ({(int)response.StatusCode} {response.StatusCode}).");
            }
            else
            {
                Console.WriteLine($"Send-now failed ({(int)response.StatusCode} {response.StatusCode}).");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Send-now failed: {ex.Message}");
        }

        continue;
    }

    Console.WriteLine("Unknown command. Type 'help'.");
}

