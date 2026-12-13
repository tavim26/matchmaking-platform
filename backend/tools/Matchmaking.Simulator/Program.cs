using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR.Client;

var baseUrl = Arg("--url", "http://localhost:5205");
var count = int.Parse(Arg("--players", "20"));
var mode = Arg("--mode", "OneVsOne");
var seconds = int.Parse(Arg("--seconds", "60"));
var pause = args.Contains("--pause");
var playersPerMatch = mode == "FiveVsFive" ? 10 : 2;

var http = new HttpClient { BaseAddress = new Uri(baseUrl + "/") };
var stats = new Stats();
var players = Enumerable.Range(1, count)
    .Select(i => new SimPlayer(i, http, baseUrl, mode, stats))
    .ToList();

Console.WriteLine($"Registering {count} players...");
await Parallel.ForEachAsync(players, new ParallelOptions { MaxDegreeOfParallelism = 16 },
    async (p, _) => await p.SetupAsync());

if (pause)
{
    Console.WriteLine("Optional: spread the ratings now, then press Enter:");
    Console.WriteLine("UPDATE \"Players\" SET \"Rating\" = 800 + floor(random() * 400)::int WHERE \"Username\" LIKE 'sim\\_%';");
    Console.ReadLine();
}

Console.WriteLine("Connecting to the hub...");
await Parallel.ForEachAsync(players, new ParallelOptions { MaxDegreeOfParallelism = 16 },
    async (p, _) => await p.ConnectAsync());

Console.WriteLine($"Running {mode} for {seconds}s with {count} players...");
await Parallel.ForEachAsync(players, new ParallelOptions { MaxDegreeOfParallelism = 32 },
    async (p, _) => await p.JoinAsync());

await Task.Delay(TimeSpan.FromSeconds(seconds));

// No more re-queueing; let the running matches finish
foreach (var p in players)
    p.Halt();
await Task.Delay(TimeSpan.FromSeconds(15));

var stillQueued = players.Count(p => p.InQueue);
var waits = stats.Waits.OrderBy(w => w).ToArray();

Console.WriteLine();
Console.WriteLine($"Matches formed:    {stats.Found / playersPerMatch}");
Console.WriteLine($"Matches completed: {stats.Completed / playersPerMatch}");
Console.WriteLine($"Matches cancelled: {stats.Cancelled / playersPerMatch}");
Console.WriteLine($"Matches disputed:  {stats.Disputed / playersPerMatch}");
Console.WriteLine($"Players still in queue: {stillQueued}");
if (waits.Length > 0)
{
    Console.WriteLine($"Wait (s): avg {waits.Average():F1}, p50 {waits[waits.Length / 2]:F1}, " +
                      $"p95 {waits[(int)(waits.Length * 0.95)]:F1}, max {waits[^1]:F1}");
}

foreach (var p in players)
    await p.StopAsync();

string Arg(string name, string fallback)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : fallback;
}

class Stats
{
    public int Found, Completed, Cancelled, Disputed;
    public ConcurrentBag<double> Waits = new();
}

record TokenDto(string Token);
record MatchFoundMsg(Guid MatchId, string Mode, DateTime AcceptDeadline, string YourTeam);
record MatchIdMsg(Guid MatchId);
record MatchCancelledMsg(Guid MatchId, bool Requeued, bool Penalized);

class SimPlayer(int index, HttpClient http, string baseUrl, string mode, Stats stats)
{
    private const string Password = "Simulator123*";
    private readonly string _username = $"sim_{index}";
    private readonly string _email = $"sim{index}@sim.local";
    private string _token = "";
    private HubConnection _hub = null!;
    private long? _waitStart;
    private volatile bool _halted;

    public bool InQueue => _waitStart is not null;

    public async Task SetupAsync()
    {
        // Registration fails when the player already exists from a previous run; login still works
        await http.PostAsJsonAsync("api/auth/register", new { username = _username, email = _email, password = Password });

        var login = await http.PostAsJsonAsync("api/auth/login", new { email = _email, password = Password });
        login.EnsureSuccessStatusCode();
        _token = (await login.Content.ReadFromJsonAsync<TokenDto>())!.Token;
    }

    public async Task ConnectAsync()
    {
        _hub = new HubConnectionBuilder()
            .WithUrl($"{baseUrl}/hubs/matchmaking", o => o.AccessTokenProvider = () => Task.FromResult<string?>(_token))
            .WithAutomaticReconnect()
            .Build();

        _hub.On<MatchFoundMsg>("MatchFound", m => _ = Safe(() => OnFoundAsync(m)));
        _hub.On<MatchIdMsg>("MatchStarted", m => _ = Safe(() => OnStartedAsync(m)));
        _hub.On<MatchCancelledMsg>("MatchCancelled", m => _ = Safe(() => OnCancelledAsync(m)));
        _hub.On<MatchIdMsg>("MatchCompleted", m =>
        {
            Interlocked.Increment(ref stats.Completed);
            _ = Safe(JoinAsync);
        });
        _hub.On<MatchIdMsg>("MatchDisputed", m =>
        {
            Interlocked.Increment(ref stats.Disputed);
            _ = Safe(JoinAsync);
        });

        await _hub.StartAsync();
    }

    public void Halt() => _halted = true;

    public async Task StopAsync()
    {
        _halted = true;
        await Safe(async () => await Post("api/queue/leave", null));
        await Safe(() => _hub.StopAsync());
    }

    public async Task JoinAsync()
    {
        while (!_halted)
        {
            _waitStart = Stopwatch.GetTimestamp();
            var response = await Post("api/queue/join", new { mode });

            if (response.StatusCode == HttpStatusCode.OK)
                return;

            _waitStart = null;

            // Already queued or in a match: nothing to do
            if (response.StatusCode == HttpStatusCode.Conflict)
                return;

            if (response.StatusCode != HttpStatusCode.TooManyRequests)
            {
                Console.WriteLine($"{_username}: join failed with {(int)response.StatusCode}");
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }

    private async Task OnFoundAsync(MatchFoundMsg match)
    {
        // A reconnect can deliver the same event again; the wait is counted once
        if (_waitStart is long start)
        {
            stats.Waits.Add(Stopwatch.GetElapsedTime(start).TotalSeconds);
            _waitStart = null;
        }

        Interlocked.Increment(ref stats.Found);
        await Task.Delay(Random.Shared.Next(200, 1500));
        await Post($"api/matches/{match.MatchId}/accept", null);
    }

    private async Task OnStartedAsync(MatchIdMsg match)
    {
        await Task.Delay(Random.Shared.Next(1000, 3000));

        // Both teams derive the same score from the match id, so the reports always agree.
        // Every player tries to report; only the team reporter is accepted by the API.
        var bytes = match.MatchId.ToByteArray();
        var loserScore = bytes[0] % 13;
        var team1Wins = bytes[1] % 2 == 0;

        await Post($"api/matches/{match.MatchId}/report", new
        {
            team1Score = team1Wins ? 13 : loserScore,
            team2Score = team1Wins ? loserScore : 13
        });
    }

    private async Task OnCancelledAsync(MatchCancelledMsg match)
    {
        Interlocked.Increment(ref stats.Cancelled);

        if (match.Requeued)
            _waitStart = Stopwatch.GetTimestamp();
        else
            await JoinAsync();
    }

    private Task<HttpResponseMessage> Post(string path, object? body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = body is null ? null : JsonContent.Create(body)
        };
        request.Headers.Authorization = new("Bearer", _token);
        return http.SendAsync(request);
    }

    private async Task Safe(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"{_username}: {ex.Message}");
        }
    }
}