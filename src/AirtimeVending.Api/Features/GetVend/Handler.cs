using AirtimeVending.Application.Results;
using AirtimeVending.Domain.Vends;
using AirtimeVending.Infrastructure.Persistence;

namespace AirtimeVending.Features.Vends.GetVend;

public sealed class GetVendHandler(VendPersistence persistence)
{
    public async Task<Result<GetVendResponse>> HandleAsync(GetVendQuery query, CancellationToken cancellationToken)
    {
        Vend? vend = await persistence.FindByReferenceAsync(query.ClientReference, cancellationToken);
        if (vend is null)
        {
            return Result<GetVendResponse>.Failure(VendErrors.NotFound);
        }

        return Result<GetVendResponse>.Success(new GetVendResponse(
            vend.Id,
            vend.ClientReference,
            vend.Msisdn,
            vend.Network,
            vend.AmountMinor,
            vend.Status,
            vend.CreatedAt,
            vend.UpdatedAt));
    }
}
