namespace AirtimeVending.Application.Results;

public sealed record ValidationError(string PropertyName, string Message);
