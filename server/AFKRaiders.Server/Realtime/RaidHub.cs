using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Hosting;
using AFKRaiders.Server.Identity;
using Microsoft.AspNetCore.SignalR;

namespace AFKRaiders.Server.Realtime;

public sealed class RaidHub(RaidCoordinator raids, IdentityConnections connections, IRevocableTicketStore tickets,
    IConfiguration configuration, InMemoryGameplayRuntimePolicy gameplayRuntime) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var http = Context.GetHttpContext();
        var raidId = http?.Request.Query["raidId"].ToString();
        var accountId = Context.User?.FindFirst(IdentityClaims.AccountId)?.Value;
        var sessionId = Context.User?.FindFirst(IdentityClaims.SessionId)?.Value;
        var generation = IdentityClaims.Generation(Context.User);

        try
        {
            if (http is null || accountId is null || sessionId is null || generation is null
                || !IdentityConfiguration.IsAllowedOrigin(http.Request, configuration)
                || !gameplayRuntime.CanAccess(accountId))
                throw new RaidAccessException("Unauthorized");
            raids.ExecuteForIdentity(accountId, generation.Value,
                token => raids.GetRaidForConnection(token, raidId ?? string.Empty));
            connections.Add(Context.ConnectionId, accountId, sessionId, Context.Abort);
            if (!tickets.HasSession(accountId, sessionId))
            {
                connections.Remove(Context.ConnectionId);
                throw new RaidAccessException("Unauthorized");
            }
            await Groups.AddToGroupAsync(Context.ConnectionId, raidId!);
            await base.OnConnectedAsync();
        }
        catch (RaidAccessException)
        {
            Context.Abort();
        }
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        connections.Remove(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

}
