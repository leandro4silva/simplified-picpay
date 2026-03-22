namespace PicPaySimplificado.Application.Interfaces;

public interface INotificationGateway
{
    Task NotifyAsync(long userId, string message, CancellationToken cancellationToken);
}
