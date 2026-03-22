using System.Text.Json;
using PicPaySimplificado.Application.Interfaces;

namespace PicPaySimplificado.Infra.Http;

public class AuthorizationGateway : IAuthorizationGateway
{
    private readonly HttpClient _httpClient;

    public AuthorizationGateway(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<bool> IsAuthorizedAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await _httpClient.GetAsync("api/v2/authorize", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var payload = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = payload.RootElement;

            if (!root.TryGetProperty("data", out var data))
            {
                return false;
            }

            if (data.TryGetProperty("authorization", out var authorization))
            {
                return InterpretAuthorizationFlag(authorization);
            }

            if (data.TryGetProperty("authorized", out var authorized))
            {
                return InterpretAuthorizationFlag(authorized);
            }

            return false;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            // JsonElement.GetString() etc. quando ValueKind não bate — não deve virar 500.
            return false;
        }
    }

    /// <summary>
    /// O serviço externo pode devolver boolean, string ("true"), número (1) ou objeto aninhado.
    /// </summary>
    private static bool InterpretAuthorizationFlag(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.String:
            {
                var s = element.GetString();
                if (string.IsNullOrWhiteSpace(s))
                {
                    return false;
                }

                return string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(s, "yes", StringComparison.OrdinalIgnoreCase)
                       || s == "1";
            }
            case JsonValueKind.Number:
                if (element.TryGetInt64(out var n))
                {
                    return n != 0;
                }

                if (element.TryGetDouble(out var d))
                {
                    return Math.Abs(d) > double.Epsilon;
                }

                return false;
            case JsonValueKind.Object:
                if (element.TryGetProperty("authorization", out var inner)
                    || element.TryGetProperty("authorized", out inner)
                    || element.TryGetProperty("value", out inner))
                {
                    return InterpretAuthorizationFlag(inner);
                }

                return false;
            default:
                return false;
        }
    }
}
