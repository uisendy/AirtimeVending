using AirtimeVending.Application.Results;
using AirtimeVending.Domain.Vends;
using AirtimeVending.Features.Vends.CreateVend;

namespace AirtimeVending.Presentation.Extensions;

public static class ResultHttpExtensions
{
    public static IResult ToHttpResult(this Result result)
    {
        if (result.IsSuccess)
        {
            return Results.NoContent();
        }

        return ToProblem(result);
    }

    public static IResult ToHttpResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return ToProblem(result);
    }

    public static IResult ToVendHttpResult(this Result<CreateVendResponse> result)
    {
        if (result.IsFailure)
        {
            return ToProblem(result);
        }

        CreateVendResponse response = result.Value!;
        if (response.Status is VendStatus.Pending or VendStatus.ReconciliationRequired)
        {
            return Results.Accepted($"/api/v1/vends/{Uri.EscapeDataString(response.ClientReference)}", response);
        }

        if (response.Replayed)
        {
            return Results.Ok(response);
        }

        return Results.Created($"/api/v1/vends/{Uri.EscapeDataString(response.ClientReference)}", response);
    }

    private static IResult ToProblem(Result result)
    {
        if (result.Error.Type == ErrorType.Validation)
        {
            Dictionary<string, string[]> errors = result.ValidationErrors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Message).Distinct().ToArray());

            return Results.ValidationProblem(
                errors,
                title: "Request validation failed",
                statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
        }

        int statusCode = result.Error.Type switch
        {
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
            ErrorType.ExternalFailure => StatusCodes.Status503ServiceUnavailable,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError,
        };

        return Results.Problem(
            statusCode: statusCode,
            title: result.Error.Code,
            detail: result.Error.Description,
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code });
    }
}
