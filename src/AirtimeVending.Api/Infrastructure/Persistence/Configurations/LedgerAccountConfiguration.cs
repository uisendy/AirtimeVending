using AirtimeVending.Domain.Ledger;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AirtimeVending.Infrastructure.Persistence.Configurations;

public sealed class LedgerAccountConfiguration : IEntityTypeConfiguration<LedgerAccount>
{
    public static readonly Guid AgentWalletLiabilityId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid VendSuspenseLiabilityId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid OperatorPayableId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public void Configure(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.ToTable("ledger_accounts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Code).HasColumnName("code").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique().HasDatabaseName("ux_ledger_accounts_code");

        builder.HasData(
            new LedgerAccount(AgentWalletLiabilityId, LedgerAccountCodes.AgentWalletLiability, "Agent wallet liability"),
            new LedgerAccount(VendSuspenseLiabilityId, LedgerAccountCodes.VendSuspenseLiability, "Vend suspense liability"),
            new LedgerAccount(OperatorPayableId, LedgerAccountCodes.OperatorPayable, "Operator payable"));
    }
}
