using System.Net;
using System.Net.Http.Json;
using AirtimeVending.Application.Operator;
using AirtimeVending.Features.Vends.CreateVend;
using AirtimeVending.Tests.Integration;

namespace AirtimeVending.Tests.Vends;

[Collection(IntegrationCollection.Name)]
public sealed class IdempotencyStressTests(PostgresFixture postgres)
{
    [Fact]
    public async Task One_hundred_concurrent_identical_requests_still_produce_one_operator_side_effect()
    {
        CountingOperatorClient operatorClient = new()
        {
            Result = OperatorResult.Success("OP-STRESS-1"),
            Delay = TimeSpan.FromMilliseconds(150),
        };

        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", AirtimeWebApplicationFactory.ApiKey);
        await factory.ResetTransactionsAsync();

        CreateVendCommand request = new("STRESS-100-001", "08031234567", "MTN", 100_000);
        Task<HttpResponseMessage>[] calls = Enumerable.Range(0, 100)
            .Select(_ => client.PostAsJsonAsync("/api/v1/vends", request))
            .ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(calls);
        DatabaseSnapshot snapshot = await factory.SnapshotAsync();

        Assert.Equal(1, operatorClient.CallCount);
        Assert.Equal(1, snapshot.VendCount);
        Assert.Equal(1, snapshot.AttemptCount);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(responses, response => Assert.Contains(response.StatusCode, new[]
        {
            HttpStatusCode.Created,
            HttpStatusCode.OK,
            HttpStatusCode.Accepted,
        }));
    }

    [Fact]
    public async Task Indeterminate_vend_is_replayed_without_calling_operator_again()
    {
        CountingOperatorClient operatorClient = new()
        {
            Result = OperatorResult.Indeterminate("OPERATOR_TIMEOUT", "Outcome unknown"),
        };

        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", AirtimeWebApplicationFactory.ApiKey);
        await factory.ResetTransactionsAsync();

        CreateVendCommand request = new("UNKNOWN-REPLAY-001", "08031234567", "MTN", 100_000);
        HttpResponseMessage first = await client.PostAsJsonAsync("/api/v1/vends", request);
        HttpResponseMessage second = await client.PostAsJsonAsync("/api/v1/vends", request);
        CreateVendResponse? replay = await second.Content.ReadFromJsonAsync<CreateVendResponse>(ApiJson.Options);

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);
        Assert.NotNull(replay);
        Assert.True(replay.Replayed);
        Assert.Equal(1, operatorClient.CallCount);
        Assert.Equal(1, (await factory.SnapshotAsync()).AttemptCount);
    }
}
