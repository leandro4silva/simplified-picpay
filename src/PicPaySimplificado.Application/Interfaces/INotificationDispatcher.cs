namespace PicPaySimplificado.Application.Interfaces;

public interface INotificationDispatcher
{
    Task EnqueueAsync(long userId, string message, CancellationToken cancellationToken);
}
