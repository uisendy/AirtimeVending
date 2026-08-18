namespace AirtimeVending.Domain.Vends;

public sealed class Vend
{
    private Vend()
    {
    }

    private Vend(Guid id, string clientReference, string msisdn, string network, long amountMinor, DateTimeOffset now)
    {
        Id = id;
        ClientReference = clientReference;
        Msisdn = msisdn;
        Network = network;
        AmountMinor = amountMinor;
        Status = VendStatus.Pending;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }
    public string ClientReference { get; private set; } = string.Empty;
    public string Msisdn { get; private set; } = string.Empty;
    public string Network { get; private set; } = string.Empty;
    public long AmountMinor { get; private set; }
    public VendStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static Vend Create(string clientReference, string msisdn, string network, long amountMinor, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientReference);
        ArgumentException.ThrowIfNullOrWhiteSpace(msisdn);
        ArgumentException.ThrowIfNullOrWhiteSpace(network);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amountMinor);

        return new Vend(Guid.NewGuid(), clientReference, msisdn, network, amountMinor, now);
    }

    public bool Matches(string msisdn, string network, long amountMinor) =>
        string.Equals(Msisdn, msisdn, StringComparison.Ordinal) &&
        string.Equals(Network, network, StringComparison.Ordinal) &&
        AmountMinor == amountMinor;

    public void MarkSucceeded(DateTimeOffset now)
    {
        EnsurePending();
        Status = VendStatus.Succeeded;
        UpdatedAt = now;
    }

    public void MarkFailed(DateTimeOffset now)
    {
        EnsurePending();
        Status = VendStatus.Failed;
        UpdatedAt = now;
    }

    public void MarkReconciliationRequired(DateTimeOffset now)
    {
        EnsurePending();
        Status = VendStatus.ReconciliationRequired;
        UpdatedAt = now;
    }

    private void EnsurePending()
    {
        if (Status != VendStatus.Pending)
        {
            throw new InvalidOperationException($"Vend {Id} cannot transition from {Status}.");
        }
    }
}
