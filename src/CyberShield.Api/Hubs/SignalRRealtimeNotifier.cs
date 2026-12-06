using CyberShield.Application.Abstractions;
using CyberShield.Application.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace CyberShield.Api.Hubs;

// Implements the Application interface IRealtimeNotifier with SignalR.
// Application does not know about SignalR at all (Dependency Inversion).
public class SignalRRealtimeNotifier(IHubContext<IncidentsHub> hub) : IRealtimeNotifier
{
    public Task IncidentCreatedAsync(IncidentDto incident, CancellationToken ct = default) =>
        hub.Clients.All.SendAsync("IncidentCreated", incident, ct);

    public Task IncidentAnalyzedAsync(IncidentDto incident, CancellationToken ct = default) =>
        hub.Clients.All.SendAsync("IncidentAnalyzed", incident, ct);

    public Task IncidentStatusChangedAsync(IncidentDto incident, CancellationToken ct = default) =>
        hub.Clients.All.SendAsync("IncidentStatusChanged", incident, ct);
}
