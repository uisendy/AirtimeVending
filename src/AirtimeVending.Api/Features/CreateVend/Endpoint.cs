using AirtimeVending.Application.Results;
using AirtimeVending.Presentation.Extensions;
using AirtimeVending.Presentation.Filters;

namespace AirtimeVending.Features.Vends.CreateVend;

public static class Endpoint
{
    public static RouteGroupBuilder MapCreateVend(this RouteGroupBuilder group)
    {
        group.MapPost("", async (
            CreateVendCommand command,
            CreateVendHandler handler,
            CancellationToken cancellationToken) =>
        {
            Result<CreateVendResponse> result = await handler.HandleAsync(command, cancellationToken);
            return result.ToVendHttpResult();
        })
        .AddEndpointFilter<ValidationFilter<CreateVendCommand>>()
        .WithName("CreateVend")
        .WithSummary("Creates an idempotent airtime vend")
        .Produces<CreateVendResponse>(StatusCodes.Status201Created)
        .Produces<CreateVendResponse>(StatusCodes.Status200OK)
        .Produces<CreateVendResponse>(StatusCodes.Status202Accepted)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
