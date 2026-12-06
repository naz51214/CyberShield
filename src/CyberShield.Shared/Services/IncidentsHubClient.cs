using System.Text.Json.Serialization;
using CyberShield.Application.Dtos;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;

namespace CyberShield.Shared.Services;

// One live event from the server, for the dashboard activity feed.
public record LiveEvent(string Name, IncidentDto Incident, DateTime ReceivedAt);

// SignalR client for /hubs/incidents (admin only). Pages subscribe to EventReceived.
public sealed class IncidentsHubClient(ApiSettings settings, AuthSession session) : IAsyncDisposable
{
    private HubConnection? _connection;

    public event Func<LiveEvent, Task>? EventReceived;
    public event Action? StateChanged;

    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public async Task StartAsync()
    {
        if (_connection is not null || !session.IsAdmin) return;

        _connection = new HubConnectionBuilder()
            .WithUrl(new Uri(new Uri(settings.BaseUrl), "hubs/incidents"),
                o => o.AccessTokenProvider = () => Task.FromResult(session.Current?.Token))
            .WithAutomaticReconnect()
            .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

        foreach (var name in new[] { "IncidentCreated", "IncidentAnalyzed", "IncidentStatusChanged" })
        {
            _connection.On<IncidentDto>(name, async dto =>
            {
                if (EventReceived is not null)
                    await EventReceived.Invoke(new LiveEvent(name, dto, DateTime.Now));
            });
        }

        _connection.Reconnecting += _ => { StateChanged?.Invoke(); return Task.CompletedTask; };
        _connection.Reconnected += _ => { StateChanged?.Invoke(); return Task.CompletedTask; };
        _connection.Closed += _ => { StateChanged?.Invoke(); return Task.CompletedTask; };

        try
        {
            await _connection.StartAsync();
        }
        catch
        {
            // API not reachable: the page still works, only without live updates.
            await DisposeAsync();
        }
        StateChanged?.Invoke();
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            var c = _connection;
            _connection = null;
            await c.DisposeAsync();
        }
    }
}
