namespace AirtimeVending.Application.Operator;

public sealed record OperatorResult(
    OperatorOutcome Outcome,
    string? OperatorReference = null,
    string? Code = null,
    string? Description = null)
{
    public static OperatorResult Success(string? operatorReference) =>
        new(OperatorOutcome.Succeeded, operatorReference);

    public static OperatorResult DefiniteFailure(string? code, string? description) =>
        new(OperatorOutcome.DefiniteFailure, Code: code, Description: description);

    public static OperatorResult Indeterminate(string? code, string? description) =>
        new(OperatorOutcome.Indeterminate, Code: code, Description: description);
}
