using System.Net;
using System.Net.Http.Json;
using AirtimeVending.Features.Diagnostics;
using AirtimeVending.Features.Ledger;
using AirtimeVending.Features.Vends.CreateVend;
using AirtimeVending.Tests.Integration;

namespace AirtimeVending.Tests.Vends;

[Collection(IntegrationCollection.Name)]
public sealed class ExaminerEndpointsIntegrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Swagger_document_loads_without_an_api_key_and_describes_shared_key_authentication()
    {
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, new CountingOperatorClient());
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/swagger/v1/swagger.json");
        string document = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("X-API-Key", document, StringComparison.Ordinal);
        Assert.Contains("/api/v1/vends", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Scalar_reference_loads_without_an_api_key_and_uses_the_swagger_document()
    {
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, new CountingOperatorClient());
        using HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/scalar");
        string page = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Airtime Vending API Reference", page, StringComparison.Ordinal);
        Assert.Contains("scalar", page, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Scenario_catalog_requires_authentication_and_lists_timeout_case()
    {
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, new CountingOperatorClient());
        using HttpClient anonymousClient = factory.CreateClient();
        using HttpClient authenticatedClient = CreateClient(factory);

        HttpResponseMessage denied = await anonymousClient.GetAsync("/api/v1/testing/scenarios");
        HttpResponseMessage response = await authenticatedClient.GetAsync("/api/v1/testing/scenarios");
        IReadOnlyList<AssessmentScenario>? scenarios = await response.Content.ReadFromJsonAsync<IReadOnlyList<AssessmentScenario>>(ApiJson.Options);

        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(scenarios);
        Assert.Contains(scenarios, scenario => scenario.Id == "timeout");
    }

    [Fact]
    public async Task Ledger_endpoint_returns_balanced_journals_for_a_successful_vend()
    {
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, new CountingOperatorClient());
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        const string reference = "LEDGER-API-001";
        HttpResponseMessage create = await client.PostAsJsonAsync(
            "/api/v1/vends",
            new CreateVendCommand(reference, "08031234567", "MTN", 100_000));
        HttpResponseMessage response = await client.GetAsync($"/api/v1/ledger/vends/{reference}");
        LedgerVerificationResponse? body = await response.Content.ReadFromJsonAsync<LedgerVerificationResponse>(ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.True(body.AllJournalsBalanced);
        Assert.Equal(2, body.Journals.Count);
        Assert.All(body.Journals, journal => Assert.True(journal.IsBalanced));
    }

    private static HttpClient CreateClient(AirtimeWebApplicationFactory factory)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", AirtimeWebApplicationFactory.ApiKey);
        return client;
    }
}
