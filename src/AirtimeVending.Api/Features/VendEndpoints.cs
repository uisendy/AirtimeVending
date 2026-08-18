namespace AirtimeVending.Features.Vends;

public static class VendEndpoints
{
    public static IEndpointRouteBuilder MapVendEndpoints(this IEndpointRouteBuilder endpoints)
    {
        RouteGroupBuilder group = endpoints.MapGroup("/api/v1/vends")
            .WithTags("Vends");

        CreateVend.Endpoint.MapCreateVend(group);
        GetVend.Endpoint.MapGetVend(group);
        return endpoints;
    }
}
