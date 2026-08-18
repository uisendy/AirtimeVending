namespace AirtimeVending.Application.Operator;

public sealed record OperatorVendRequest(
    string ClientReference,
    string Msisdn,
    string Network,
    long AmountMinor);
