using AirtimeVending.Application.Results;
using AirtimeVending.Presentation.Extensions;

namespace AirtimeVending.Features.Vends.GetVend;

public static class Endpoint
{
    public static RouteGroupBuilder MapGetVend(this RouteGroupBuilder group)
    {
        group.MapGet("/{clientReference}", async (
            string clientReference,
            GetVendHandler handler,
            CancellationToken cancellationToken) =>
        {
            Result<GetVendResponse> result =
                await handler.HandleAsync(new GetVendQuery(clientReference), cancellationToken);
            return result.ToHttpResult();
        })
        .WithName("GetVend")
        .WithSummary("Gets a vend by client reference")
        .Produces<GetVendResponse>()
        .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
