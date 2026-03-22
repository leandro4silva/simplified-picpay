using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using PicPaySimplificado.Domain.Enums;

namespace PicPaySimplificado.EndToEndTests;

public class TransferEndpointTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public TransferEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostTransfer_ShouldReturnOk_WhenDataIsValid()
    {
        var payerId = await CreateUser(
            "Pagador E2E",
            "11144477735",
            "payer-e2e@local.com",
            UserType.Common,
            150m
        );

        var payeeId = await CreateUser(
            "Lojista E2E",
            "12345678909",
            "payee-e2e@local.com",
            UserType.Merchant,
            0m
        );
        payerId.Should().BeGreaterThan(0);
        payeeId.Should().BeGreaterThan(0);

        var response = await _client.PostAsJsonAsync("/transfer", new
        {
            value = 50m,
            payer = payerId,
            payee = payeeId
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        json.GetProperty("data").GetProperty("value").GetDecimal().Should().Be(50m);
    }

    [Fact]
    public async Task GetUserTransfers_ShouldReturnHistory()
    {
        var payerId = await CreateUser(
            "Pagador Historico",
            "52998224725",
            "payer-history@local.com",
            UserType.Common,
            200m
        );

        var payeeId = await CreateUser(
            "Recebedor Historico",
            "11222333000181",
            "payee-history@local.com",
            UserType.Merchant,
            0m
        );

        var transferResponse = await _client.PostAsJsonAsync("/transfer", new
        {
            value = 20m,
            payer = payerId,
            payee = payeeId
        });
        transferResponse.EnsureSuccessStatusCode();

        var historyResponse = await _client.GetAsync($"/users/{payerId}/transfers");
        historyResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var historyJson = await historyResponse.Content.ReadFromJsonAsync<JsonElement>();
        var data = historyJson.GetProperty("data");
        data.ValueKind.Should().Be(JsonValueKind.Array);
        data.GetArrayLength().Should().BeGreaterThan(0);
    }

    private async Task<long> CreateUser(
        string fullName,
        string document,
        string email,
        UserType userType,
        decimal initialBalance
    )
    {
        var response = await _client.PostAsJsonAsync("/users", new
        {
            fullName,
            document,
            email,
            password = "123456",
            userType,
            initialBalance
        });

        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("data").GetProperty("id").GetInt64();
    }
}
