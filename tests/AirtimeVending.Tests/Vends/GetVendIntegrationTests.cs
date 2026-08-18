using System.Net;
using System.Net.Http.Json;
using AirtimeVending.Features.Vends.CreateVend;
using AirtimeVending.Features.Vends.GetVend;
using AirtimeVending.Tests.Integration;

namespace AirtimeVending.Tests.Vends;

[Collection(IntegrationCollection.Name)]
public sealed class GetVendIntegrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Existing_vend_can_be_read_by_client_reference()
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        const string reference = "GET-001";
        HttpResponseMessage create = await client.PostAsJsonAsync(
            "/api/v1/vends",
            new CreateVendCommand(reference, "08031234567", "MTN", 100_000));
        create.EnsureSuccessStatusCode();

        HttpResponseMessage response = await client.GetAsync($"/api/v1/vends/{reference}");
        GetVendResponse? body = await response.Content.ReadFromJsonAsync<GetVendResponse>(ApiJson.Options);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(reference, body.ClientReference);
    }

    [Fact]
    public async Task Unknown_reference_returns_not_found()
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        HttpResponseMessage response = await client.GetAsync("/api/v1/vends/DOES-NOT-EXIST");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static HttpClient CreateClient(AirtimeWebApplicationFactory factory)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", AirtimeWebApplicationFactory.ApiKey);
        return client;
    }
}
