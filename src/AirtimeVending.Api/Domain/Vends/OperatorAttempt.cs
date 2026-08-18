namespace AirtimeVending.Domain.Vends;

public sealed class OperatorAttempt
{
    private OperatorAttempt()
    {
    }

    private OperatorAttempt(Guid id, Guid vendId, int attemptNumber, DateTimeOffset startedAt)
    {
        Id = id;
        VendId = vendId;
        AttemptNumber = attemptNumber;
        Status = OperatorAttemptStatus.Started;
        StartedAt = startedAt;
    }

    public Guid Id { get; private set; }
    public Guid VendId { get; private set; }
    public int AttemptNumber { get; private set; }
    public OperatorAttemptStatus Status { get; private set; }
    public string? OperatorReference { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorDescription { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public static OperatorAttempt Start(Guid vendId, int attemptNumber, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attemptNumber);
        return new OperatorAttempt(Guid.NewGuid(), vendId, attemptNumber, now);
    }

    public void CompleteSuccess(string? operatorReference, DateTimeOffset now)
    {
        EnsureStarted();
        Status = OperatorAttemptStatus.Succeeded;
        OperatorReference = operatorReference;
        CompletedAt = now;
    }

    public void CompleteDefiniteFailure(string? code, string? description, DateTimeOffset now)
    {
        EnsureStarted();
        Status = OperatorAttemptStatus.DefiniteFailure;
        ErrorCode = code;
        ErrorDescription = description;
        CompletedAt = now;
    }

    public void CompleteIndeterminate(string? code, string? description, DateTimeOffset now)
    {
        EnsureStarted();
        Status = OperatorAttemptStatus.Indeterminate;
        ErrorCode = code;
        ErrorDescription = description;
        CompletedAt = now;
    }

    private void EnsureStarted()
    {
        if (Status != OperatorAttemptStatus.Started)
        {
            throw new InvalidOperationException($"Operator attempt {Id} is already {Status}.");
        }
    }
}
