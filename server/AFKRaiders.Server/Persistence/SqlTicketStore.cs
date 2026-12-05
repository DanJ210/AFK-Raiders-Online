using System.Security.Claims;
using AFKRaiders.Server.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace AFKRaiders.Server.Persistence;

public sealed class SqlTicketStore(
    IDbContextFactory<AfkDbContext> databaseFactory,
    TimeProvider time) : IRevocableTicketStore
{
    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        await using var database = await databaseFactory.CreateDbContextAsync();
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var key = IdentityClaims.NewSessionId();
            if (await database.SessionTickets.AsNoTracking()
                    .AnyAsync(row => row.Key == key))
                continue;
            database.SessionTickets.Add(ToEntity(key, ticket));
            await database.SaveChangesAsync();
            return key;
        }
        throw new InvalidOperationException("Unable to allocate a unique authentication ticket key.");
    }

    public async Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        await using var database = await databaseFactory.CreateDbContextAsync();
        var now = time.GetUtcNow();
        var expiresAt = ticket.Properties.ExpiresUtc?.ToUniversalTime()
            ?? throw new InvalidOperationException("Authentication tickets require an explicit expiry.");
        var serialized = TicketSerializer.Default.Serialize(ticket);
        await database.SessionTickets
            .Where(candidate => candidate.Key == key)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(row => row.AccountId,
                    ticket.Principal.FindFirstValue(IdentityClaims.AccountId))
                .SetProperty(row => row.SessionId,
                    ticket.Principal.FindFirstValue(IdentityClaims.SessionId))
                .SetProperty(row => row.Ticket, serialized)
                .SetProperty(row => row.LastSeenAtUtc, now)
                .SetProperty(row => row.ExpiresAtUtc, expiresAt));
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        await using var database = await databaseFactory.CreateDbContextAsync();
        var row = await database.SessionTickets.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Key == key);
        if (row is null) return null;
        var now = time.GetUtcNow();
        if (row.ExpiresAtUtc <= now)
        {
            await database.SessionTickets
                .Where(candidate =>
                    candidate.Key == key
                    && candidate.ExpiresAtUtc <= now)
                .ExecuteDeleteAsync();
            return null;
        }
        return TicketSerializer.Default.Deserialize(row.Ticket);
    }

    public async Task RemoveAsync(string key)
    {
        await using var database = await databaseFactory.CreateDbContextAsync();
        await database.SessionTickets.Where(candidate => candidate.Key == key).ExecuteDeleteAsync();
    }

    public void RevokeAccount(string accountId)
    {
        using var database = databaseFactory.CreateDbContext();
        database.SessionTickets.Where(ticket => ticket.AccountId == accountId).ExecuteDelete();
    }

    public bool HasSession(string accountId, string sessionId)
    {
        using var database = databaseFactory.CreateDbContext();
        return database.SessionTickets.AsNoTracking().Any(ticket =>
            ticket.AccountId == accountId
            && ticket.SessionId == sessionId
            && ticket.ExpiresAtUtc > time.GetUtcNow());
    }

    private SessionTicketEntity ToEntity(string key, AuthenticationTicket ticket)
    {
        var row = new SessionTicketEntity
        {
            Key = key,
            Ticket = TicketSerializer.Default.Serialize(ticket)
        };
        Apply(row, ticket);
        return row;
    }

    private void Apply(SessionTicketEntity row, AuthenticationTicket ticket)
    {
        row.AccountId = ticket.Principal.FindFirstValue(IdentityClaims.AccountId);
        row.SessionId = ticket.Principal.FindFirstValue(IdentityClaims.SessionId);
        row.Ticket = TicketSerializer.Default.Serialize(ticket);
        var now = time.GetUtcNow();
        row.CreatedAtUtc = row.CreatedAtUtc == default ? now : row.CreatedAtUtc;
        row.LastSeenAtUtc = now;
        row.ExpiresAtUtc = ticket.Properties.ExpiresUtc?.ToUniversalTime()
            ?? throw new InvalidOperationException("Authentication tickets require an explicit expiry.");
    }
}
