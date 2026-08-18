using AirtimeVending.Application.Results;
using AirtimeVending.Application.Validation;
using AirtimeVending.Presentation.Extensions;

namespace AirtimeVending.Presentation.Filters;

/// <summary>
/// Validates a bound request before the feature handler executes.
/// Validation failures are expected outcomes and are returned as Result/ProblemDetails,
/// while business rules remain inside the feature/domain layers.
/// </summary>
public sealed class ValidationFilter<TRequest>(IValidationHandler<TRequest> validationHandler) : IEndpointFilter
    where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        TRequest? request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid request",
                detail: $"A request body of type {typeof(TRequest).Name} is required.");
        }

        Result validation = await validationHandler.ValidateAsync(request, context.HttpContext.RequestAborted);
        return validation.IsFailure
            ? validation.ToHttpResult()
            : await next(context);
    }
}
