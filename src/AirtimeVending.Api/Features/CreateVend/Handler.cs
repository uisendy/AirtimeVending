using AirtimeVending.Application.Operator;
using AirtimeVending.Application.Results;
using AirtimeVending.Domain.Vends;
using AirtimeVending.Infrastructure.Persistence;

namespace AirtimeVending.Features.Vends.CreateVend;

public sealed class CreateVendHandler(
    VendPersistence persistence,
    IOperatorClient operatorClient,
    ILogger<CreateVendHandler> logger)
{
    public async Task<Result<CreateVendResponse>> HandleAsync(
        CreateVendCommand command,
        CancellationToken cancellationToken)
    {
        VendClaim claim = await persistence.ClaimAsync(
            command.ClientReference,
            command.Msisdn,
            command.Network,
            command.AmountMinor,
            cancellationToken);

        if (!claim.Vend.Matches(command.Msisdn, command.Network, command.AmountMinor))
        {
            logger.LogWarning(
                "Idempotency conflict for ClientReference={ClientReference} VendId={VendId}",
                command.ClientReference,
                claim.Vend.Id);
            return Result<CreateVendResponse>.Failure(VendErrors.ReferenceConflict);
        }

        if (!claim.IsOwner)
        {
            return Result<CreateVendResponse>.Success(ToResponse(claim.Vend, replayed: true));
        }

        logger.LogInformation(
            "Vend claimed. VendId={VendId} ClientReference={ClientReference} AmountMinor={AmountMinor}",
            claim.Vend.Id,
            claim.Vend.ClientReference,
            claim.Vend.AmountMinor);

        // Once the durable claim exists, client disconnect must not abandon the financial state transition.
        // OperatorClient applies its own bounded timeout; finalization is persisted independently of request cancellation.
        OperatorResult operatorResult = await operatorClient.VendAsync(
            new OperatorVendRequest(claim.Vend.ClientReference, claim.Vend.Msisdn, claim.Vend.Network, claim.Vend.AmountMinor),
            CancellationToken.None);

        logger.LogInformation(
            "Operator outcome received. VendId={VendId} ClientReference={ClientReference} OperatorOutcome={OperatorOutcome} OperatorReference={OperatorReference}",
            claim.Vend.Id,
            claim.Vend.ClientReference,
            operatorResult.Outcome,
            operatorResult.OperatorReference);

        await persistence.FinalizeAsync(claim.Vend.Id, operatorResult, CancellationToken.None);
        Vend finalized = (await persistence.FindByReferenceAsync(claim.Vend.ClientReference, CancellationToken.None))!;

        logger.LogInformation(
            "Vend finalized. VendId={VendId} ClientReference={ClientReference} Status={Status} OperatorOutcome={OperatorOutcome}",
            finalized.Id,
            finalized.ClientReference,
            finalized.Status,
            operatorResult.Outcome);

        return Result<CreateVendResponse>.Success(ToResponse(finalized, replayed: false));
    }

    private static CreateVendResponse ToResponse(Vend vend, bool replayed) =>
        new(vend.Id, vend.ClientReference, vend.Status, replayed);
}
