using AirtimeVending.Application.Results;
using FluentValidation;

namespace AirtimeVending.Application.Validation;

public sealed class ValidationHandler<T>(IEnumerable<IValidator<T>> validators) : IValidationHandler<T>
{
    private readonly IReadOnlyCollection<IValidator<T>> _validators = validators.ToArray();

    public async Task<Result> ValidateAsync(T request, CancellationToken cancellationToken = default)
    {
        if (_validators.Count == 0)
        {
            return Result.Success();
        }

        ValidationContext<T> context = new(request);
        FluentValidation.Results.ValidationResult[] results = await Task.WhenAll(
            _validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));

        ValidationError[] errors = results
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .Select(failure => new ValidationError(failure.PropertyName, failure.ErrorMessage))
            .Distinct()
            .ToArray();

        return errors.Length == 0 ? Result.Success() : Result.ValidationFailure(errors);
    }
}
