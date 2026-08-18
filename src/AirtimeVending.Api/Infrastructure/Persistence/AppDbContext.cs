using AirtimeVending.Domain.Ledger;
using AirtimeVending.Domain.Vends;
using Microsoft.EntityFrameworkCore;

namespace AirtimeVending.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Vend> Vends => Set<Vend>();
    public DbSet<OperatorAttempt> OperatorAttempts => Set<OperatorAttempt>();
    public DbSet<LedgerAccount> LedgerAccounts => Set<LedgerAccount>();
    public DbSet<LedgerJournal> LedgerJournals => Set<LedgerJournal>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
