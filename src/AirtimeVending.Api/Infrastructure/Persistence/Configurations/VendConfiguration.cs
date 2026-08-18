using AirtimeVending.Domain.Vends;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirtimeVending.Infrastructure.Persistence.Configurations;

public sealed class VendConfiguration : IEntityTypeConfiguration<Vend>
{
    public void Configure(EntityTypeBuilder<Vend> builder)
    {
        builder.ToTable("vends");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.ClientReference).HasColumnName("client_reference").HasMaxLength(100).IsRequired();
        builder.Property(x => x.Msisdn).HasColumnName("msisdn").HasMaxLength(20).IsRequired();
        builder.Property(x => x.Network).HasColumnName("network").HasMaxLength(20).IsRequired();
        builder.Property(x => x.AmountMinor).HasColumnName("amount_minor").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasIndex(x => x.ClientReference)
            .IsUnique()
            .HasDatabaseName("ux_vends_client_reference");

        builder.ToTable(table => table.HasCheckConstraint("ck_vends_amount_positive", "amount_minor > 0"));
    }
}
