using System.Threading.Channels;
using PostalTracking.Core.Events;

namespace PostalTracking.Infrastructure.Messaging;

public class InMemoryEventChannel
{
    private readonly Channel<ShipmentStatusChangedEvent> _channel;

    public InMemoryEventChannel(int capacity = 500)
    {
        var options = new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        };
        _channel = Channel.CreateBounded<ShipmentStatusChangedEvent>(options);
    }

    public async ValueTask PublishAsync(ShipmentStatusChangedEvent @event, CancellationToken cancellationToken = default)
    {
        await _channel.Writer.WriteAsync(@event, cancellationToken);
    }

    public IAsyncEnumerable<ShipmentStatusChangedEvent> ReadAllAsync(CancellationToken cancellationToken = default)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
