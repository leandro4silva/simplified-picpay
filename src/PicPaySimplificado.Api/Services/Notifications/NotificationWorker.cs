using PicPaySimplificado.Application.Interfaces;

namespace PicPaySimplificado.Api.Services.Notifications;

public class NotificationWorker : BackgroundService
{
    private readonly InMemoryNotificationDispatcher _dispatcher;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NotificationWorker> _logger;

    public NotificationWorker(
        InMemoryNotificationDispatcher dispatcher,
        IServiceScopeFactory scopeFactory,
        ILogger<NotificationWorker> logger
    )
    {
        _dispatcher = dispatcher;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            NotificationQueueMessage message;
            try
            {
                message = await _dispatcher.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var gateway = scope.ServiceProvider.GetRequiredService<INotificationGateway>();
                await gateway.NotifyAsync(message.UserId, message.Message, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Falha ao enviar notificação para UserId {UserId}", message.UserId);
            }
        }
    }
}
