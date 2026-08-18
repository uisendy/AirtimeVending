using AirtimeVending.Domain.Vends;

namespace AirtimeVending.Features.Vends.CreateVend;

public sealed record CreateVendResponse(
    Guid TransactionId,
    string ClientReference,
    VendStatus Status,
    bool Replayed);
