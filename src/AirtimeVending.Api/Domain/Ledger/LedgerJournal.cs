namespace AirtimeVending.Domain.Ledger;

public sealed class LedgerJournal
{
    private readonly List<LedgerEntry> _entries = [];

    private LedgerJournal()
    {
    }

    private LedgerJournal(Guid id, Guid vendId, LedgerPostingType postingType, DateTimeOffset createdAt)
    {
        Id = id;
        VendId = vendId;
        PostingType = postingType;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public Guid VendId { get; private set; }
    public LedgerPostingType PostingType { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public IReadOnlyCollection<LedgerEntry> Entries => _entries;

    public static LedgerJournal Transfer(
        Guid vendId,
        LedgerPostingType postingType,
        Guid debitAccountId,
        Guid creditAccountId,
        long amountMinor,
        DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountMinor);
        LedgerJournal journal = new(Guid.NewGuid(), vendId, postingType, now);
        journal._entries.Add(LedgerEntry.Debit(journal.Id, debitAccountId, amountMinor));
        journal._entries.Add(LedgerEntry.Credit(journal.Id, creditAccountId, amountMinor));
        return journal;
    }
}
