namespace AirtimeVending.Infrastructure.Operator;

public sealed class OperatorOptions
{
    public const string SectionName = "Operator";

    public string BaseUrl { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 2;
}
