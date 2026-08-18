using System.Net;
using System.Text.Json;
using AirtimeVending.Application.Operator;
using Microsoft.Extensions.Options;

namespace AirtimeVending.Infrastructure.Operator;

public sealed class OperatorClient(
    HttpClient httpClient,
    IOptions<OperatorOptions> options,
    ILogger<OperatorClient> logger) : IOperatorClient
{
    private readonly OperatorOptions _options = options.Value;

    public async Task<OperatorResult> VendAsync(OperatorVendRequest request, CancellationToken cancellationToken)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(_options.TimeoutSeconds));
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            using HttpResponseMessage response = await httpClient.PostAsJsonAsync(
                "vends",
                new OperatorWireRequest(request.ClientReference, request.Msisdn, request.Network, request.AmountMinor),
                linked.Token);

            if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity)
            {
                OperatorWireResponse? rejected = null;
                try
                {
                    rejected = await response.Content.ReadFromJsonAsync<OperatorWireResponse>(cancellationToken: CancellationToken.None);
                }
                catch (JsonException)
                {
                    // The provisional development contract treats 400/422 themselves as proof of rejection.
                }

                return OperatorResult.DefiniteFailure(
                    rejected?.Code ?? $"HTTP_{(int)response.StatusCode}",
                    rejected?.Message ?? "The operator explicitly rejected the vend request.");
            }

            if (!response.IsSuccessStatusCode)
            {
                return OperatorResult.Indeterminate(
                    $"HTTP_{(int)response.StatusCode}",
                    "The operator returned a server-side failure; processing status cannot be proven.");
            }

            OperatorWireResponse? payload = await response.Content.ReadFromJsonAsync<OperatorWireResponse>(
                cancellationToken: CancellationToken.None);

            return payload?.Status?.ToLowerInvariant() switch
            {
                "success" => OperatorResult.Success(payload.OperatorReference),
                "failed" => OperatorResult.DefiniteFailure(payload.Code ?? "OPERATOR_REJECTED", payload.Message),
                _ => OperatorResult.Indeterminate("UNRECOGNIZED_RESPONSE", "Operator response did not prove success or failure."),
            };
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Operator call timed out for ClientReference={ClientReference}", request.ClientReference);
            return OperatorResult.Indeterminate("OPERATOR_TIMEOUT", "The operator outcome is unknown after timeout.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "Operator transport failure for ClientReference={ClientReference}", request.ClientReference);
            return OperatorResult.Indeterminate("OPERATOR_TRANSPORT", "The operator outcome cannot be proven after a transport failure.");
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Malformed operator response for ClientReference={ClientReference}", request.ClientReference);
            return OperatorResult.Indeterminate("OPERATOR_MALFORMED_RESPONSE", "The operator returned an unreadable response.");
        }
    }

    private sealed record OperatorWireRequest(string ClientReference, string Msisdn, string Network, long AmountMinor);
    private sealed record OperatorWireResponse(string? Status, string? OperatorReference, string? Code, string? Message);
}
