namespace AirtimeVending.Domain.Ledger;

public sealed class LedgerAccount
{
    private LedgerAccount()
    {
    }

    public LedgerAccount(Guid id, string code, string name)
    {
        Id = id;
        Code = code;
        Name = name;
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
}
