using System.Threading.Channels;
using CyberShield.Application.Abstractions;

namespace CyberShield.Infrastructure.Messaging;

// In-memory queue (producer/consumer). The API adds incident ids, the AnalysisWorker reads them.
// Registered as a Singleton so producer and consumer share the same channel.
public class ChannelAnalysisQueue : IAnalysisQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions { SingleReader = true });

    public ValueTask EnqueueAsync(Guid incidentId, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(incidentId, ct);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}
