using AirtimeVending.Application.Results;

namespace AirtimeVending.Features.Vends;

public static class VendErrors
{
    public static readonly Error ReferenceConflict = new(
        "Vend.ClientReferenceConflict",
        "The client reference has already been used with different transaction details.",
        ErrorType.Conflict);

    public static readonly Error NotFound = new(
        "Vend.NotFound",
        "The requested vend was not found.",
        ErrorType.NotFound);
}
