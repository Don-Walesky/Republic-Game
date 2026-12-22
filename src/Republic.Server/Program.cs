using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.RateLimiting;
using Republic.Core.Networking;

var data = Path.GetFullPath(Environment.GetEnvironmentVariable("REPUBLIC_DATA") ?? "saves/closed-test");
Directory.CreateDirectory(data);
using var lease = File.Open(Path.Combine(data, "world.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
var roster = Path.Combine(data, "players.json");
var players = File.Exists(roster)
    ? JsonSerializer.Deserialize<Dictionary<string, Player>>(File.ReadAllText(roster))! : new();
var hasher = new PasswordHasher<string>();
if (args is ["invite", var login, var name])
{
    if (players.ContainsKey(login) || !System.Text.RegularExpressions.Regex.IsMatch(login, "^[a-z0-9_-]{3,32}$")
        || name.Length is < 3 or > 60 || players.Values.Any(p => p.Name == name))
        throw new ArgumentException("Choose a unique lowercase login and nation.");
    var secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
    players.Add(login, new(Guid.NewGuid().ToString("N"), name, hasher.HashPassword(login, secret)));
    File.WriteAllText(roster + ".tmp", JsonSerializer.Serialize(players));
    File.Move(roster + ".tmp", roster, true);
    Console.WriteLine(secret);
    return;
}
if (players.Count == 0) throw new InvalidOperationException("Provision a player using invite LOGIN NATION first.");
var builder = WebApplication.CreateBuilder(args);
var origin = new Uri(builder.Configuration["REPUBLIC_ORIGIN"] ?? "https://localhost:5001");
var local = builder.Environment.IsDevelopment() && origin.IsLoopback && origin.Scheme == "http";
if (!local && origin.Scheme != "https") throw new InvalidOperationException("HTTPS origin required.");
var cookie = local ? "office" : "__Host-office";
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 4096);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext,string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress + ":" +
            (ctx.Request.Path == "/api/login" ? "login" : "office"), _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = ctx.Request.Path == "/api/login" ? 20 : 600,
                Window = TimeSpan.FromMinutes(1)
            }));
});
builder.Services.AddSingleton(new OfficeWorld(data, players.Values));
builder.Services.AddHostedService(s => s.GetRequiredService<OfficeWorld>());
var app = builder.Build();
var sessions = new ConcurrentDictionary<string, Session>();
bool Authorized(HttpContext ctx, out Session? session)
{
    session = null;
    if (!ctx.Request.Cookies.TryGetValue(cookie, out var token) || !sessions.TryGetValue(token, out session))
        return false;
    if (session.Expires > DateTimeOffset.UtcNow) return true;
    sessions.TryRemove(token, out _);
    return false;
}
app.UseDefaultFiles();
var types = new FileExtensionContentTypeProvider();
types.Mappings[".pck"] = "application/octet-stream";
types.Mappings[".wasm"] = "application/wasm";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = types });
app.UseRateLimiter();
app.UseWebSockets();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.CacheControl = "no-store";
    if ((HttpMethods.IsPost(ctx.Request.Method) || ctx.WebSockets.IsWebSocketRequest)
        && ctx.Request.Headers.Origin != origin.GetLeftPart(UriPartial.Authority))
    {
        ctx.Response.StatusCode = 403;
        return;
    }
    await next();
});
app.MapGet("/health", () => Results.Ok());
app.MapPost("/api/login", (Login input, HttpContext ctx) =>
{
    var found = players.TryGetValue(input.LoginName ?? "", out var player);
    var hash = (player ?? players.Values.First()).Hash;
    var valid = hasher.VerifyHashedPassword(input.LoginName ?? "", hash, input.Secret ?? "");
    if (!found || valid == PasswordVerificationResult.Failed) return Results.Unauthorized();
    foreach (var pair in sessions)
        if (pair.Value.Expires <= DateTimeOffset.UtcNow || pair.Value.Player == player!.Id)
            sessions.TryRemove(pair.Key, out _);
    var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    sessions[token] = new(player!.Id, DateTimeOffset.UtcNow.AddHours(4));
    ctx.Response.Cookies.Append(cookie, token, new CookieOptions
    {
        Path = "/", Secure = !local, HttpOnly = true, SameSite = SameSiteMode.Strict
    });
    return Results.Ok(new { player.Name });
});
app.MapPost("/api/logout", (HttpContext ctx) =>
{
    if (ctx.Request.Cookies.TryGetValue(cookie, out var token)) sessions.TryRemove(token, out _);
    ctx.Response.Cookies.Delete(cookie, new CookieOptions { Path = "/", Secure = !local });
    return Results.Ok();
});
app.MapGet("/api/office", (HttpContext ctx, OfficeWorld world) =>
{
    if (!Authorized(ctx, out var session)) return Results.Unauthorized();
    var office = world.Host.ReadOffice(session!.Player);
    return office == null ? Results.StatusCode(403) : Results.Ok(office);
});
app.MapPost("/api/active", (HttpContext ctx, OfficeWorld world) =>
{
    if (!Authorized(ctx, out var session)) return Results.Unauthorized();
    var office = world.Host.ActiveOffice(session!.Player);
    return office == null ? Results.Conflict() : Results.Ok(office);
});
app.MapPost("/api/decision", (HttpContext ctx, OfficeWorld world, Command command) =>
{
    if (!Authorized(ctx, out var session)) return Results.Unauthorized();
    var player = session!.Player;
    var result = command.StoryId == "office"
        ? world.Host.SubmitOfficeAction(player, command.ChoiceId, command.RequestId)
        : world.Host.SubmitStoryChoice(player, OfficeWorld.CountryId(player),
        command.StoryId, command.ChoiceId, command.RequestId);
    return result == null ? Results.Conflict() : Results.Ok(result);
});
app.MapGet("/api/clock", async (HttpContext ctx, OfficeWorld world) =>
{
    if (!Authorized(ctx, out _)) { ctx.Response.StatusCode = 401; return; }
    if (!ctx.WebSockets.IsWebSocketRequest) { ctx.Response.StatusCode = 400; return; }
    using var ws = await ctx.WebSockets.AcceptWebSocketAsync();
    using var end = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted, app.Lifetime.ApplicationStopping);
    try
    {
        var receive = ws.ReceiveAsync(new ArraySegment<byte>(new byte[1]), end.Token);
        while (Authorized(ctx, out _) && !receive.IsCompleted)
        {
            await ws.SendAsync(JsonSerializer.SerializeToUtf8Bytes(world.Host.CurrentClock.Tick),
                WebSocketMessageType.Text, true, end.Token);
            await Task.WhenAny(receive, Task.Delay(5000, end.Token));
            end.Token.ThrowIfCancellationRequested();
        }
        if (ws.State is WebSocketState.Open or WebSocketState.CloseReceived)
            await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Session ended", end.Token);
    }
    catch (OperationCanceledException) { }
    catch (WebSocketException) { }
});
app.Run();

record Player(string Id, string Name, string Hash);
record Session(string Player, DateTimeOffset Expires);
record Login(string LoginName, string Secret);
record Command(string StoryId, string ChoiceId, string RequestId);
