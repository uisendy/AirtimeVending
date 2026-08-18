using AirtimeVending.Domain.Ledger;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirtimeVending.Infrastructure.Persistence.Configurations;

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("ledger_entries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.JournalId).HasColumnName("journal_id");
        builder.Property(x => x.AccountId).HasColumnName("account_id");
        builder.Property(x => x.Side).HasColumnName("side").HasConversion<string>().HasMaxLength(10);
        builder.Property(x => x.AmountMinor).HasColumnName("amount_minor");

        builder.HasOne<LedgerAccount>().WithMany().HasForeignKey(x => x.AccountId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("ck_ledger_entries_amount_positive", "amount_minor > 0"));
    }
}
