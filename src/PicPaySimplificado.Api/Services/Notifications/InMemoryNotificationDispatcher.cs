using System.Threading.Channels;
using PicPaySimplificado.Application.Interfaces;

namespace PicPaySimplificado.Api.Services.Notifications;

public class InMemoryNotificationDispatcher : INotificationDispatcher
{
    private readonly Channel<NotificationQueueMessage> _channel;

    public InMemoryNotificationDispatcher()
    {
        _channel = Channel.CreateUnbounded<NotificationQueueMessage>();
    }

    public Task EnqueueAsync(long userId, string message, CancellationToken cancellationToken)
        => _channel.Writer.WriteAsync(new NotificationQueueMessage(userId, message), cancellationToken).AsTask();

    public Task<NotificationQueueMessage> DequeueAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAsync(cancellationToken).AsTask();
}
