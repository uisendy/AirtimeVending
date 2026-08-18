namespace AirtimeVending.Features.Vends.CreateVend;

public sealed record CreateVendCommand(
    string ClientReference,
    string Msisdn,
    string Network,
    long AmountMinor);
