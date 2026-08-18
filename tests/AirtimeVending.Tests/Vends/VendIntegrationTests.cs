using System.Net;
using System.Net.Http.Json;
using AirtimeVending.Application.Operator;
using AirtimeVending.Domain.Ledger;
using AirtimeVending.Domain.Vends;
using AirtimeVending.Features.Vends.CreateVend;
using AirtimeVending.Tests.Integration;

namespace AirtimeVending.Tests.Vends;

[Collection(IntegrationCollection.Name)]
public sealed class VendIntegrationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Ten_concurrent_identical_requests_produce_exactly_one_operator_vend()
    {
        CountingOperatorClient operatorClient = new()
        {
            Result = OperatorResult.Success("OP-CONCURRENT-1"),
            Delay = TimeSpan.FromMilliseconds(250),
        };

        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        CreateVendCommand request = ValidRequest("CONCURRENT-001");
        Task<HttpResponseMessage>[] calls = Enumerable.Range(0, 10)
            .Select(_ => client.PostAsJsonAsync("/api/v1/vends", request))
            .ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(calls);
        DatabaseSnapshot snapshot = await factory.SnapshotAsync();

        Assert.Equal(1, operatorClient.CallCount);
        Assert.Equal(1, snapshot.VendCount);
        Assert.Equal(1, snapshot.AttemptCount);
        Assert.Equal(2, snapshot.PostingTypes.Count);
        Assert.Contains(LedgerPostingType.Reservation, snapshot.PostingTypes);
        Assert.Contains(LedgerPostingType.Capture, snapshot.PostingTypes);
        Assert.Equal(4, snapshot.Entries.Count);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.All(responses, response => Assert.Contains(response.StatusCode, new[]
        {
            HttpStatusCode.Created,
            HttpStatusCode.OK,
            HttpStatusCode.Accepted,
        }));
        AssertBalanced(snapshot);
    }

    [Fact]
    public async Task Concurrent_conflicting_payloads_still_allow_only_one_operator_side_effect()
    {
        CountingOperatorClient operatorClient = new()
        {
            Result = OperatorResult.Success("OP-CONFLICT-RACE-1"),
            Delay = TimeSpan.FromMilliseconds(200),
        };

        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        CreateVendCommand amountA = ValidRequest("CONFLICT-RACE-001");
        CreateVendCommand amountB = amountA with { AmountMinor = 250_000 };
        Task<HttpResponseMessage>[] calls = Enumerable.Range(0, 10)
            .Select(index => client.PostAsJsonAsync("/api/v1/vends", index % 2 == 0 ? amountA : amountB))
            .ToArray();

        HttpResponseMessage[] responses = await Task.WhenAll(calls);
        DatabaseSnapshot snapshot = await factory.SnapshotAsync();

        Assert.Equal(1, operatorClient.CallCount);
        Assert.Equal(1, snapshot.VendCount);
        Assert.Equal(1, snapshot.AttemptCount);
        Assert.Contains(responses, response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        AssertBalanced(snapshot);
    }

    [Fact]
    public async Task Sequential_same_reference_and_same_payload_replays_without_second_operator_call()
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        CreateVendCommand request = ValidRequest("REPLAY-001");
        HttpResponseMessage first = await client.PostAsJsonAsync("/api/v1/vends", request);
        HttpResponseMessage second = await client.PostAsJsonAsync("/api/v1/vends", request);
        CreateVendResponse? replay = await second.Content.ReadFromJsonAsync<CreateVendResponse>(ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.NotNull(replay);
        Assert.True(replay.Replayed);
        Assert.Equal(1, operatorClient.CallCount);
        AssertBalanced(await factory.SnapshotAsync());
    }

    [Fact]
    public async Task Same_reference_with_different_amount_returns_conflict_and_never_vends_twice()
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        CreateVendCommand first = ValidRequest("CONFLICT-001");
        CreateVendCommand changed = first with { AmountMinor = first.AmountMinor + 50_000 };

        HttpResponseMessage firstResponse = await client.PostAsJsonAsync("/api/v1/vends", first);
        HttpResponseMessage conflictResponse = await client.PostAsJsonAsync("/api/v1/vends", changed);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, conflictResponse.StatusCode);
        Assert.Equal(1, operatorClient.CallCount);
        Assert.Equal(1, (await factory.SnapshotAsync()).VendCount);
    }

    [Theory]
    [InlineData("08039999999", "MTN")]
    [InlineData("08031234567", "AIRTEL")]
    public async Task Same_reference_with_different_canonical_identity_returns_conflict(
        string changedMsisdn,
        string changedNetwork)
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        CreateVendCommand first = ValidRequest("IDENTITY-CONFLICT-001");
        CreateVendCommand changed = first with { Msisdn = changedMsisdn, Network = changedNetwork };

        HttpResponseMessage firstResponse = await client.PostAsJsonAsync("/api/v1/vends", first);
        HttpResponseMessage secondResponse = await client.PostAsJsonAsync("/api/v1/vends", changed);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(1, operatorClient.CallCount);
        Assert.Equal(1, (await factory.SnapshotAsync()).VendCount);
    }

    [Fact]
    public async Task Invalid_request_is_rejected_before_business_or_operator_processing()
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        CreateVendCommand invalid = ValidRequest("INVALID-001") with { AmountMinor = 0 };
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/vends", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, operatorClient.CallCount);
        Assert.Equal(0, (await factory.SnapshotAsync()).VendCount);
    }

    [Fact]
    public async Task Missing_api_key_is_rejected_before_business_or_operator_processing()
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = factory.CreateClient();
        await factory.ResetTransactionsAsync();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/vends", ValidRequest("NO-AUTH-001"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, operatorClient.CallCount);
        Assert.Equal(0, (await factory.SnapshotAsync()).VendCount);
    }

    [Fact]
    public async Task Indeterminate_operator_outcome_is_not_guessed_and_reservation_remains_in_suspense()
    {
        CountingOperatorClient operatorClient = new()
        {
            Result = OperatorResult.Indeterminate("OPERATOR_TIMEOUT", "Committed outcome unknown"),
        };
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/vends", ValidRequest("UNKNOWN-001"));
        CreateVendResponse? body = await response.Content.ReadFromJsonAsync<CreateVendResponse>(ApiJson.Options);
        DatabaseSnapshot snapshot = await factory.SnapshotAsync();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(VendStatus.ReconciliationRequired, body.Status);
        Assert.Equal(1, operatorClient.CallCount);
        Assert.Equal(new[] { LedgerPostingType.Reservation }, snapshot.PostingTypes);
        Assert.Equal(2, snapshot.Entries.Count);
        AssertBalanced(snapshot);
    }

    [Fact]
    public async Task Definite_operator_failure_releases_reserved_value()
    {
        CountingOperatorClient operatorClient = new()
        {
            Result = OperatorResult.DefiniteFailure("REJECTED", "Rejected by operator"),
        };
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = CreateClient(factory);
        await factory.ResetTransactionsAsync();

        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/vends", ValidRequest("FAILED-001"));
        CreateVendResponse? body = await response.Content.ReadFromJsonAsync<CreateVendResponse>(ApiJson.Options);
        DatabaseSnapshot snapshot = await factory.SnapshotAsync();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(VendStatus.Failed, body.Status);
        Assert.Equal(new[] { LedgerPostingType.Reservation, LedgerPostingType.Release }, snapshot.PostingTypes);
        AssertBalanced(snapshot);
    }

    private static HttpClient CreateClient(AirtimeWebApplicationFactory factory)
    {
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", AirtimeWebApplicationFactory.ApiKey);
        return client;
    }

    private static CreateVendCommand ValidRequest(string reference) =>
        new(reference, "08031234567", "MTN", 100_000);

    private static void AssertBalanced(DatabaseSnapshot snapshot)
    {
        foreach (IGrouping<Guid, EntrySnapshot> journal in snapshot.Entries.GroupBy(x => x.JournalId))
        {
            long debits = journal.Where(x => x.Side == EntrySide.Debit).Sum(x => x.AmountMinor);
            long credits = journal.Where(x => x.Side == EntrySide.Credit).Sum(x => x.AmountMinor);
            Assert.Equal(debits, credits);
            Assert.True(debits > 0);
        }
    }
}
