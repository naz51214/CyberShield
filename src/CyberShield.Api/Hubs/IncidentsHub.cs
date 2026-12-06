using CyberShield.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CyberShield.Api.Hubs;

// SignalR hub at /hubs/incidents. Only admins can connect.
// The server pushes: IncidentCreated, IncidentAnalyzed, IncidentStatusChanged.
[Authorize(Roles = Roles.Admin)]
public class IncidentsHub : Hub
{
    public const string Path = "/hubs/incidents";
}
