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
        var row = await database.SessionTickets.SingleOrDefaultAsync(candidate => candidate.Key == key);
        if (row is null) return;
        Apply(row, ticket);
        await database.SaveChangesAsync();
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key)
    {
        await using var database = await databaseFactory.CreateDbContextAsync();
        var row = await database.SessionTickets.SingleOrDefaultAsync(candidate => candidate.Key == key);
        if (row is null) return null;
        if (row.ExpiresAtUtc <= time.GetUtcNow())
        {
            database.SessionTickets.Remove(row);
            await database.SaveChangesAsync();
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
