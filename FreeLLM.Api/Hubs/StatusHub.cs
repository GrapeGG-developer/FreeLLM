using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace FreeLLM.Api.Hubs;

/// <summary>
/// SignalR hub for real-time status updates
/// </summary>
public class StatusHub : Hub
{
    private static readonly ConcurrentDictionary<string, string> _connections = new();

    /// <summary>
    /// Client connected
    /// </summary>
    public override async Task OnConnectedAsync()
    {
        _connections.TryAdd(Context.ConnectionId, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    /// <summary>
    /// Client disconnected
    /// </summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _connections.TryRemove(Context.ConnectionId, out _);
        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Broadcast status update to all clients
    /// </summary>
    public static async Task BroadcastStatusUpdate(IHubContext<StatusHub> hub, object status)
    {
        await hub.Clients.All.SendAsync("StatusUpdate", status);
    }

    /// <summary>
    /// Broadcast a log line to all connected dashboard clients.
    /// </summary>
    public static async Task BroadcastLog(IHubContext<StatusHub> hub, string message)
    {
        try
        {
            await hub.Clients.All.SendAsync("LogMessage", message);
        }
        catch { }
    }

    /// <summary>
    /// Get connection count
    /// </summary>
    public static int GetConnectionCount() => _connections.Count;
}
