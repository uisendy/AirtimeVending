using AirtimeVending.Application.Operator;
using AirtimeVending.Domain.Ledger;
using AirtimeVending.Domain.Vends;
using AirtimeVending.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace AirtimeVending.Infrastructure.Persistence;

/// <summary>
/// Owns the two short local database transactions around a vend:
/// durable claim/reservation before the operator call, then finalization after the call.
/// No database transaction is held open while waiting on the external operator.
/// </summary>
public sealed class VendPersistence(AppDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<VendClaim> ClaimAsync(
        string clientReference,
        string msisdn,
        string network,
        long amountMinor,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        Vend candidate = Vend.Create(clientReference, msisdn, network, amountMinor, now);

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // PostgreSQL arbitrates concurrent ownership atomically. ON CONFLICT avoids using
        // an expected unique-key race as exception-driven control flow.
        int inserted = await dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO vends
                (id, client_reference, msisdn, network, amount_minor, status, created_at, updated_at)
            VALUES
                ({candidate.Id}, {candidate.ClientReference}, {candidate.Msisdn}, {candidate.Network},
                 {candidate.AmountMinor}, {candidate.Status.ToString()}, {candidate.CreatedAt}, {candidate.UpdatedAt})
            ON CONFLICT (client_reference) DO NOTHING;
            """,
            cancellationToken);

        if (inserted == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();

            Vend existing = await dbContext.Vends
                .AsNoTracking()
                .SingleAsync(x => x.ClientReference == clientReference, cancellationToken);

            return new VendClaim(existing, false);
        }

        OperatorAttempt attempt = OperatorAttempt.Start(candidate.Id, 1, now);
        LedgerJournal reservation = LedgerJournal.Transfer(
            candidate.Id,
            LedgerPostingType.Reservation,
            LedgerAccountConfiguration.AgentWalletLiabilityId,
            LedgerAccountConfiguration.VendSuspenseLiabilityId,
            amountMinor,
            now);

        dbContext.OperatorAttempts.Add(attempt);
        dbContext.LedgerJournals.Add(reservation);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        dbContext.ChangeTracker.Clear();

        return new VendClaim(candidate, true);
    }

    public Task<Vend?> FindByReferenceAsync(string clientReference, CancellationToken cancellationToken) =>
        dbContext.Vends.AsNoTracking().SingleOrDefaultAsync(x => x.ClientReference == clientReference, cancellationToken);

    public async Task FinalizeAsync(Guid vendId, OperatorResult operatorResult, CancellationToken cancellationToken)
    {
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        Vend vend = await dbContext.Vends.SingleAsync(x => x.Id == vendId, cancellationToken);
        OperatorAttempt attempt = await dbContext.OperatorAttempts
            .SingleAsync(x => x.VendId == vendId && x.AttemptNumber == 1, cancellationToken);

        DateTimeOffset now = timeProvider.GetUtcNow();

        switch (operatorResult.Outcome)
        {
            case OperatorOutcome.Succeeded:
                attempt.CompleteSuccess(operatorResult.OperatorReference, now);
                vend.MarkSucceeded(now);
                dbContext.LedgerJournals.Add(LedgerJournal.Transfer(
                    vend.Id,
                    LedgerPostingType.Capture,
                    LedgerAccountConfiguration.VendSuspenseLiabilityId,
                    LedgerAccountConfiguration.OperatorPayableId,
                    vend.AmountMinor,
                    now));
                break;

            case OperatorOutcome.DefiniteFailure:
                attempt.CompleteDefiniteFailure(operatorResult.Code, operatorResult.Description, now);
                vend.MarkFailed(now);
                dbContext.LedgerJournals.Add(LedgerJournal.Transfer(
                    vend.Id,
                    LedgerPostingType.Release,
                    LedgerAccountConfiguration.VendSuspenseLiabilityId,
                    LedgerAccountConfiguration.AgentWalletLiabilityId,
                    vend.AmountMinor,
                    now));
                break;

            case OperatorOutcome.Indeterminate:
                attempt.CompleteIndeterminate(operatorResult.Code, operatorResult.Description, now);
                vend.MarkReconciliationRequired(now);
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(operatorResult), operatorResult.Outcome, "Unknown operator outcome.");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
