using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace AirtimeVending.Presentation.Middleware;

public sealed class ApiKeyMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-API-Key";

    public async Task InvokeAsync(HttpContext context, IOptions<ApiKeyOptions> options)
    {
        if (context.Request.Path.StartsWithSegments("/health") ||
            context.Request.Path.StartsWithSegments("/swagger") ||
            context.Request.Path.StartsWithSegments("/scalar"))
        {
            await next(context);
            return;
        }

        string supplied = context.Request.Headers[HeaderName].ToString();
        if (!Matches(supplied, options.Value.Value))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Authentication failed",
                detail: "A valid shared API key is required.").ExecuteAsync(context);
            return;
        }

        await next(context);
    }

    private static bool Matches(string supplied, string expected)
    {
        if (string.IsNullOrEmpty(supplied) || string.IsNullOrEmpty(expected))
        {
            return false;
        }

        byte[] suppliedHash = SHA256.HashData(Encoding.UTF8.GetBytes(supplied));
        byte[] expectedHash = SHA256.HashData(Encoding.UTF8.GetBytes(expected));
        return CryptographicOperations.FixedTimeEquals(suppliedHash, expectedHash);
    }
}
