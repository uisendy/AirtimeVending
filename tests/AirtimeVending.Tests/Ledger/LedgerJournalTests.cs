using AirtimeVending.Domain.Ledger;

namespace AirtimeVending.Tests.Ledger;

public sealed class LedgerJournalTests
{
    [Fact]
    public void Transfer_always_creates_equal_debit_and_credit_in_minor_units()
    {
        LedgerJournal journal = LedgerJournal.Transfer(
            Guid.NewGuid(),
            LedgerPostingType.Reservation,
            Guid.NewGuid(),
            Guid.NewGuid(),
            123_456,
            DateTimeOffset.UtcNow);

        Assert.Equal(2, journal.Entries.Count);
        long debits = journal.Entries.Where(x => x.Side == EntrySide.Debit).Sum(x => x.AmountMinor);
        long credits = journal.Entries.Where(x => x.Side == EntrySide.Credit).Sum(x => x.AmountMinor);
        Assert.Equal(123_456, debits);
        Assert.Equal(debits, credits);
    }

    [Fact]
    public void Transfer_rejects_non_positive_amount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LedgerJournal.Transfer(
            Guid.NewGuid(),
            LedgerPostingType.Reservation,
            Guid.NewGuid(),
            Guid.NewGuid(),
            0,
            DateTimeOffset.UtcNow));
    }
}
