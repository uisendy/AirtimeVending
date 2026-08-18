using AirtimeVending.Domain.Ledger;
using AirtimeVending.Domain.Vends;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirtimeVending.Infrastructure.Persistence.Configurations;

public sealed class LedgerJournalConfiguration : IEntityTypeConfiguration<LedgerJournal>
{
    public void Configure(EntityTypeBuilder<LedgerJournal> builder)
    {
        builder.ToTable("ledger_journals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.VendId).HasColumnName("vend_id");
        builder.Property(x => x.PostingType).HasColumnName("posting_type").HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");

        builder.HasOne<Vend>().WithMany().HasForeignKey(x => x.VendId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(x => x.Entries).WithOne().HasForeignKey(x => x.JournalId).OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(x => x.Entries).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.VendId, x.PostingType })
            .IsUnique()
            .HasDatabaseName("ux_ledger_journals_vend_posting");
    }
}
