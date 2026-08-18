namespace AirtimeVending.Domain.Ledger;

public sealed class LedgerEntry
{
    private LedgerEntry()
    {
    }

    private LedgerEntry(Guid id, Guid journalId, Guid accountId, EntrySide side, long amountMinor)
    {
        Id = id;
        JournalId = journalId;
        AccountId = accountId;
        Side = side;
        AmountMinor = amountMinor;
    }

    public Guid Id { get; private set; }
    public Guid JournalId { get; private set; }
    public Guid AccountId { get; private set; }
    public EntrySide Side { get; private set; }
    public long AmountMinor { get; private set; }

    public static LedgerEntry Debit(Guid journalId, Guid accountId, long amountMinor) =>
        Create(journalId, accountId, EntrySide.Debit, amountMinor);

    public static LedgerEntry Credit(Guid journalId, Guid accountId, long amountMinor) =>
        Create(journalId, accountId, EntrySide.Credit, amountMinor);

    private static LedgerEntry Create(Guid journalId, Guid accountId, EntrySide side, long amountMinor)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountMinor);
        return new LedgerEntry(Guid.NewGuid(), journalId, accountId, side, amountMinor);
    }
}
