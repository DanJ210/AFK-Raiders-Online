using System.Security.Claims;
using System.Security.Cryptography;
using AFKRaiders.Server.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.WebUtilities;

namespace AFKRaiders.Server.Identity;

internal static class IdentityClaims
{
    public const string AccountId = "afk:account";
    public const string SessionId = "afk:session";
    public const string SessionGeneration = "afk:session-generation";
    public const string Issuer = "afk:issuer";
    public const string SubjectHash = "afk:subject";
    public const string DevelopmentSlot = "afk:development-slot";

    public static string NewSessionId() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    public static ClaimsPrincipal Principal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));

    public static long? Generation(ClaimsPrincipal? principal) =>
        long.TryParse(principal?.FindFirstValue(SessionGeneration),
            System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var value)
            ? value : null;
}

public interface IRevocableTicketStore : ITicketStore
{
    void RevokeAccount(string accountId);
    bool HasSession(string accountId, string sessionId);
}

public sealed class InMemoryTicketStore(TimeProvider time) : IRevocableTicketStore
{
    private readonly object gate = new();
    private readonly Dictionary<string, byte[]> tickets = new(StringComparer.Ordinal);

    public Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        lock (gate)
        {
            string key;
            do { key = IdentityClaims.NewSessionId(); } while (tickets.ContainsKey(key));
            tickets.Add(key, TicketSerializer.Default.Serialize(ticket));
            return Task.FromResult(key);
        }
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        lock (gate)
        {
            if (tickets.ContainsKey(key))
                tickets[key] = TicketSerializer.Default.Serialize(ticket);
        }
        return Task.CompletedTask;
    }

    public Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        lock (gate)
        {
            if (!tickets.TryGetValue(key, out var serialized))
                return Task.FromResult<AuthenticationTicket?>(null);
            var ticket = TicketSerializer.Default.Deserialize(serialized);
            if (ticket?.Properties.ExpiresUtc is not { } expires || expires <= time.GetUtcNow())
            {
                tickets.Remove(key);
                return Task.FromResult<AuthenticationTicket?>(null);
            }
            return Task.FromResult<AuthenticationTicket?>(ticket);
        }
    }

    public Task RemoveAsync(string key)
    {
        lock (gate) tickets.Remove(key);
        return Task.CompletedTask;
    }

    public void RevokeAccount(string accountId)
    {
        lock (gate)
        {
            foreach (var key in tickets
                .Where(entry => TicketSerializer.Default.Deserialize(entry.Value)?.Principal
                    .FindFirstValue(IdentityClaims.AccountId) == accountId)
                .Select(entry => entry.Key).ToArray())
                tickets.Remove(key);
        }
    }

    public bool HasSession(string accountId, string sessionId)
    {
        lock (gate)
        {
            return tickets.Values.Any(serialized =>
            {
                var ticket = TicketSerializer.Default.Deserialize(serialized);
                return ticket?.Properties.ExpiresUtc > time.GetUtcNow()
                    && ticket.Principal.FindFirstValue(IdentityClaims.AccountId) == accountId
                    && ticket.Principal.FindFirstValue(IdentityClaims.SessionId) == sessionId;
            });
        }
    }
}

public sealed class IdentityConnections
{
    private readonly object gate = new();
    private readonly Dictionary<string, (string AccountId, string SessionId, Action Abort)> connections = [];

    public void Add(string connectionId, string accountId, string sessionId, Action abort)
    {
        lock (gate) connections.Add(connectionId, (accountId, sessionId, abort));
    }

    public void Remove(string connectionId)
    {
        lock (gate) connections.Remove(connectionId);
    }

    public void AbortAccount(string accountId) => AbortWhere(connection => connection.AccountId == accountId);
    public void AbortSession(string sessionId) => AbortWhere(connection => connection.SessionId == sessionId);

    private void AbortWhere(Func<(string AccountId, string SessionId, Action Abort), bool> predicate)
    {
        Action[] abort;
        lock (gate)
        {
            var matching = connections.Where(entry => predicate(entry.Value)).ToArray();
            abort = matching.Select(entry => entry.Value.Abort).ToArray();
            foreach (var entry in matching) connections.Remove(entry.Key);
        }
        foreach (var action in abort) action();
    }
}

internal sealed class DeletedAccountCleanup(RaidCoordinator coordinator, TimeProvider time) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), time);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            coordinator.CleanupDeletedIdentityAccounts();
    }
}
