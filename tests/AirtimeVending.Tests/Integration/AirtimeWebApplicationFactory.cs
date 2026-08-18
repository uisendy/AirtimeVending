using AirtimeVending.Application.Operator;
using AirtimeVending.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AirtimeVending.Tests.Integration;

public sealed class AirtimeWebApplicationFactory(
    string connectionString,
    CountingOperatorClient operatorClient) : WebApplicationFactory<Program>
{
    public const string ApiKey = "integration-test-api-key-12345";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Postgres"] = connectionString,
                ["ApiKey:Value"] = ApiKey,
                ["Database:AutoMigrate"] = "true",
                ["Operator:BaseUrl"] = "http://operator.test/",
                ["Operator:TimeoutSeconds"] = "2",
            });
        });

        builder.ConfigureServices(services =>
        {
            // WebApplicationFactory may append appsettings after the in-memory configuration
            // source. Register the Testcontainer connection explicitly so tests never fall
            // back to the intentionally blank production-safe appsettings value.
            services.RemoveAll<AppDbContext>();
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

            services.RemoveAll<IOperatorClient>();
            services.AddSingleton<IOperatorClient>(operatorClient);
        });
    }

    public async Task ResetTransactionsAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "DELETE FROM ledger_entries; DELETE FROM ledger_journals; DELETE FROM operator_attempts; DELETE FROM vends;");
    }

    public async Task CorruptOneLedgerEntryAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.ExecuteSqlRawAsync(
            "UPDATE ledger_entries SET amount_minor = amount_minor + 1 WHERE id = (SELECT id FROM ledger_entries LIMIT 1);");
    }

    public async Task<DatabaseSnapshot> SnapshotAsync()
    {
        using IServiceScope scope = Services.CreateScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var journals = await dbContext.LedgerJournals.AsNoTracking().OrderBy(x => x.CreatedAt).ToListAsync();
        var entries = await dbContext.LedgerEntries.AsNoTracking().ToListAsync();

        return new DatabaseSnapshot(
            await dbContext.Vends.AsNoTracking().CountAsync(),
            await dbContext.OperatorAttempts.AsNoTracking().CountAsync(),
            journals.Select(x => x.PostingType).ToArray(),
            entries.Select(x => new EntrySnapshot(x.JournalId, x.Side, x.AmountMinor)).ToArray());
    }
}

public sealed record DatabaseSnapshot(
    int VendCount,
    int AttemptCount,
    IReadOnlyCollection<AirtimeVending.Domain.Ledger.LedgerPostingType> PostingTypes,
    IReadOnlyCollection<EntrySnapshot> Entries);

public sealed record EntrySnapshot(
    Guid JournalId,
    AirtimeVending.Domain.Ledger.EntrySide Side,
    long AmountMinor);
