using System.Net.Http.Json;
using PicPaySimplificado.Application.Interfaces;

namespace PicPaySimplificado.Infra.Http;

public class NotificationGateway : INotificationGateway
{
    private readonly HttpClient _httpClient;

    public NotificationGateway(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task NotifyAsync(long userId, string message, CancellationToken cancellationToken)
    {
        var body = new
        {
            userId,
            message
        };

        using var response = await _httpClient.PostAsJsonAsync("api/v1/notify", body, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
