using AirtimeVending.Domain.Vends;

namespace AirtimeVending.Features.Vends.GetVend;

public sealed record GetVendResponse(
    Guid TransactionId,
    string ClientReference,
    string Msisdn,
    string Network,
    long AmountMinor,
    VendStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
