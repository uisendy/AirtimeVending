using AirtimeVending.Domain.Vends;

namespace AirtimeVending.Infrastructure.Persistence;

public sealed record VendClaim(Vend Vend, bool IsOwner);
