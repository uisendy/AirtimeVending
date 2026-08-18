using AirtimeVending.Application.Results;

namespace AirtimeVending.Application.Validation;

public interface IValidationHandler<in T>
{
    Task<Result> ValidateAsync(T request, CancellationToken cancellationToken = default);
}
