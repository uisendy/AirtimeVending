using AirtimeVending.Domain.Ledger;
using AirtimeVending.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AirtimeVending.Features.Ledger;

public static class LedgerEndpoints
{
    public static IEndpointRouteBuilder MapLedgerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/v1/ledger/vends/{clientReference}", GetVerificationAsync)
            .WithName("GetVendLedgerVerification")
            .WithTags("Ledger")
            .WithSummary("Shows the journals and balance check for one vend")
            .WithDescription("A read-only examiner endpoint. It returns every journal line for the vend and independently reports debit and credit totals.")
            .Produces<LedgerVerificationResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> GetVerificationAsync(
        string clientReference,
        AppDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var vend = await dbContext.Vends.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ClientReference == clientReference, cancellationToken);
        if (vend is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "VEND_NOT_FOUND", detail: "No vend exists for the supplied client reference.");
        }

        List<LedgerLine> lines = await (
            from journal in dbContext.LedgerJournals.AsNoTracking()
            join entry in dbContext.LedgerEntries.AsNoTracking() on journal.Id equals entry.JournalId
            join account in dbContext.LedgerAccounts.AsNoTracking() on entry.AccountId equals account.Id
            where journal.VendId == vend.Id
            orderby journal.CreatedAt, journal.Id, entry.Side
            select new LedgerLine(journal.Id, journal.PostingType, entry.Side, entry.AmountMinor, account.Code)
        ).ToListAsync(cancellationToken);

        IReadOnlyList<JournalVerification> journals = lines
            .GroupBy(line => new { line.JournalId, line.PostingType })
            .Select(group =>
            {
                long debitTotal = group.Where(line => line.Side == EntrySide.Debit).Sum(line => line.AmountMinor);
                long creditTotal = group.Where(line => line.Side == EntrySide.Credit).Sum(line => line.AmountMinor);
                return new JournalVerification(group.Key.JournalId, group.Key.PostingType, debitTotal, creditTotal, debitTotal > 0 && debitTotal == creditTotal, group.ToArray());
            })
            .ToArray();

        return Results.Ok(new LedgerVerificationResponse(
            vend.ClientReference,
            vend.Status,
            vend.AmountMinor,
            journals.All(journal => journal.IsBalanced),
            journals));
    }
}

public sealed record LedgerVerificationResponse(
    string ClientReference,
    Domain.Vends.VendStatus VendStatus,
    long AmountMinor,
    bool AllJournalsBalanced,
    IReadOnlyList<JournalVerification> Journals);

public sealed record JournalVerification(
    Guid JournalId,
    LedgerPostingType PostingType,
    long DebitTotalMinor,
    long CreditTotalMinor,
    bool IsBalanced,
    IReadOnlyList<LedgerLine> Entries);

public sealed record LedgerLine(
    Guid JournalId,
    LedgerPostingType PostingType,
    EntrySide Side,
    long AmountMinor,
    string AccountCode);
