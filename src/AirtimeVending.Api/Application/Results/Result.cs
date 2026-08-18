namespace AirtimeVending.Application.Results;

public class Result
{
    protected Result(bool isSuccess, Error error, IReadOnlyCollection<ValidationError>? validationErrors = null)
    {
        if (isSuccess && error != Error.None)
        {
            throw new ArgumentException("A successful result cannot contain an error.", nameof(error));
        }

        if (!isSuccess && error == Error.None)
        {
            throw new ArgumentException("A failed result must contain an error.", nameof(error));
        }

        IsSuccess = isSuccess;
        Error = error;
        ValidationErrors = validationErrors ?? Array.Empty<ValidationError>();
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }
    public IReadOnlyCollection<ValidationError> ValidationErrors { get; }

    public static Result Success() => new(true, Error.None);

    public static Result Failure(Error error) => new(false, error);

    public static Result ValidationFailure(IReadOnlyCollection<ValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
        {
            throw new ArgumentException("At least one validation error is required.", nameof(errors));
        }

        return new Result(false, new Error("Validation.Failed", "One or more validation errors occurred.", ErrorType.Validation), errors);
    }
}

public sealed class Result<T> : Result
{
    private Result(T? value, bool isSuccess, Error error, IReadOnlyCollection<ValidationError>? validationErrors = null)
        : base(isSuccess, error, validationErrors)
    {
        Value = value;
    }

    public T? Value { get; }

    public static Result<T> Success(T value) => new(value, true, Error.None);

    public static new Result<T> Failure(Error error) => new(default, false, error);

    public static new Result<T> ValidationFailure(IReadOnlyCollection<ValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
        {
            throw new ArgumentException("At least one validation error is required.", nameof(errors));
        }

        return new Result<T>(default, false, new Error("Validation.Failed", "One or more validation errors occurred.", ErrorType.Validation), errors);
    }
}
