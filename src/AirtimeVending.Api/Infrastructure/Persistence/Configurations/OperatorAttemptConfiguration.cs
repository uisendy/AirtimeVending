using AirtimeVending.Domain.Vends;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirtimeVending.Infrastructure.Persistence.Configurations;

public sealed class OperatorAttemptConfiguration : IEntityTypeConfiguration<OperatorAttempt>
{
    public void Configure(EntityTypeBuilder<OperatorAttempt> builder)
    {
        builder.ToTable("operator_attempts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.VendId).HasColumnName("vend_id");
        builder.Property(x => x.AttemptNumber).HasColumnName("attempt_number");
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.OperatorReference).HasColumnName("operator_reference").HasMaxLength(100);
        builder.Property(x => x.ErrorCode).HasColumnName("error_code").HasMaxLength(100);
        builder.Property(x => x.ErrorDescription).HasColumnName("error_description").HasMaxLength(500);
        builder.Property(x => x.StartedAt).HasColumnName("started_at");
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at");

        builder.HasOne<Vend>().WithMany().HasForeignKey(x => x.VendId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.VendId, x.AttemptNumber }).IsUnique().HasDatabaseName("ux_operator_attempts_vend_attempt");
    }
}
