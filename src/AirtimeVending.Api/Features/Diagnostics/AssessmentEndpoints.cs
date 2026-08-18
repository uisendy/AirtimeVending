namespace AirtimeVending.Features.Diagnostics;

/// <summary>
/// Read-only catalogue for reviewers using the local deterministic operator simulator.
/// It documents the inputs to send to the normal vend endpoint; it never creates a vend itself.
/// </summary>
public static class AssessmentEndpoints
{
    public static IEndpointRouteBuilder MapAssessmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/testing/scenarios", () => Results.Ok(_scenarios))
            .WithName("GetAssessmentScenarios")
            .WithTags("Assessment scenarios")
            .WithSummary("Lists browser-testable assessment scenarios")
            .WithDescription("Use the supplied payloads against POST /api/v1/vends. The deterministic suffixes apply only to the local development simulator.")
            .Produces<IReadOnlyList<AssessmentScenario>>();

        return endpoints;
    }

    private static readonly IReadOnlyList<AssessmentScenario> _scenarios =
    [
        new("success", "Successful vend", "POST /api/v1/vends", "Use a new client reference and an MSISDN that does not end in a reserved suffix.",
            new ScenarioVendRequest("EXAM-SUCCESS-001", "08031234567", "MTN", 100000), "201 Created; status Succeeded."),
        new("replay", "Safe duplicate replay", "POST /api/v1/vends", "Repeat the exact successful request with the same client reference.",
            new ScenarioVendRequest("EXAM-SUCCESS-001", "08031234567", "MTN", 100000), "200 OK; replayed true; no second operator call."),
        new("conflict", "Same reference with different request", "POST /api/v1/vends", "Reuse a prior client reference but change the amount, MSISDN, or network.",
            new ScenarioVendRequest("EXAM-SUCCESS-001", "08031234567", "MTN", 200000), "409 Conflict; the original transaction remains unchanged."),
        new("validation", "Invalid request", "POST /api/v1/vends", "Send a non-positive amount or omit a required field.",
            new ScenarioVendRequest("EXAM-INVALID-001", "08031234567", "MTN", 0), "400 Bad Request; no vend is created."),
        new("rejection", "Operator rejects without processing", "POST /api/v1/vends", "For the local simulator, use an MSISDN ending 1111.",
            new ScenarioVendRequest("EXAM-REJECT-001", "080312341111", "MTN", 100000), "201 Created; status Failed; reservation and release entries exist."),
        new("timeout", "Timeout after possible remote commit", "POST /api/v1/vends", "For the local simulator, use an MSISDN ending 2222.",
            new ScenarioVendRequest("EXAM-TIMEOUT-001", "080312342222", "MTN", 100000), "202 Accepted; status ReconciliationRequired; do not resend the vend."),
        new("malformed", "Malformed successful response", "POST /api/v1/vends", "For the local simulator, use an MSISDN ending 3333.",
            new ScenarioVendRequest("EXAM-MALFORMED-001", "080312343333", "MTN", 100000), "202 Accepted; status ReconciliationRequired."),
        new("operator-server-error", "Operator server failure", "POST /api/v1/vends", "For the local simulator, use an MSISDN ending 4444.",
            new ScenarioVendRequest("EXAM-ERROR-001", "080312344444", "MTN", 100000), "202 Accepted; status ReconciliationRequired."),
        new("concurrency", "Concurrent duplicate protection", "POST /api/v1/vends", "Send the same valid request ten times concurrently from a REST client or load tool.",
            new ScenarioVendRequest("EXAM-CONCURRENT-001", "08031234567", "MTN", 100000), "One 201 Created; remaining callers receive 200 or 202; one durable vend and one operator attempt."),
    ];
}

public sealed record AssessmentScenario(
    string Id,
    string Title,
    string Endpoint,
    string HowToRun,
    ScenarioVendRequest Request,
    string ExpectedResult);

public sealed record ScenarioVendRequest(string ClientReference, string Msisdn, string Network, long AmountMinor);
