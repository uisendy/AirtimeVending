using System.Net.Http.Json;
using AirtimeVending.Domain.Ledger;
using AirtimeVending.Features.Vends.CreateVend;
using AirtimeVending.Tests.Integration;
using Npgsql;

namespace AirtimeVending.Tests.Ledger;

[Collection(IntegrationCollection.Name)]
public sealed class LedgerDatabaseInvariantTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Database_rejects_an_unbalanced_journal_even_if_application_code_is_bypassed()
    {
        CountingOperatorClient operatorClient = new();
        using AirtimeWebApplicationFactory factory = new(postgres.ConnectionString, operatorClient);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-Key", AirtimeWebApplicationFactory.ApiKey);
        await factory.ResetTransactionsAsync();

        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/v1/vends",
            new CreateVendCommand("DB-BALANCE-001", "08031234567", "MTN", 100_000));
        response.EnsureSuccessStatusCode();

        PostgresException exception = await Assert.ThrowsAsync<PostgresException>(factory.CorruptOneLedgerEntryAsync);
        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);

        DatabaseSnapshot snapshot = await factory.SnapshotAsync();
        foreach (IGrouping<Guid, EntrySnapshot> journal in snapshot.Entries.GroupBy(x => x.JournalId))
        {
            long debits = journal.Where(x => x.Side == EntrySide.Debit).Sum(x => x.AmountMinor);
            long credits = journal.Where(x => x.Side == EntrySide.Credit).Sum(x => x.AmountMinor);
            Assert.Equal(debits, credits);
        }
    }
}
