using AirtimeVending.Application.Operator;
using AirtimeVending.Application.Validation;
using AirtimeVending.Features.Vends.CreateVend;
using AirtimeVending.Features.Vends.GetVend;
using AirtimeVending.Infrastructure.Operator;
using AirtimeVending.Infrastructure.Persistence;
using AirtimeVending.Presentation.Middleware;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

namespace AirtimeVending.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<CreateVendValidator>();
        services.AddScoped(typeof(IValidationHandler<>), typeof(ValidationHandler<>));
        services.AddScoped<CreateVendHandler>();
        services.AddScoped<GetVendHandler>();
        services.AddScoped<VendPersistence>();
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        return services;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddOptions<OperatorOptions>()
            .Bind(configuration.GetSection(OperatorOptions.SectionName))
            .Validate(options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _), "Operator:BaseUrl must be an absolute URL.")
            .Validate(options => options.TimeoutSeconds is > 0 and <= 60, "Operator:TimeoutSeconds must be between 1 and 60.")
            .ValidateOnStart();

        services.AddHttpClient<IOperatorClient, OperatorClient>((provider, client) =>
        {
            OperatorOptions options = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<OperatorOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute);
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        services.AddOptions<ApiKeyOptions>()
            .Bind(configuration.GetSection(ApiKeyOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Value) && options.Value.Length >= 16, "ApiKey:Value must contain at least 16 characters.")
            .ValidateOnStart();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("postgres", tags: ["ready"]);
        services.AddProblemDetails();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Airtime Vending API",
                Version = "v1",
                Description = "A small airtime vending service designed to demonstrate durable idempotency, accounting entries, and safe handling of uncertain operator outcomes.",
            });
            options.AddSecurityDefinition(ApiKeyMiddleware.HeaderName, new OpenApiSecurityScheme
            {
                Description = "Enter the shared API key. Swagger sends it as the X-API-Key request header.",
                Name = ApiKeyMiddleware.HeaderName,
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecuritySchemeReference(ApiKeyMiddleware.HeaderName, document, null),
                    []
                },
            });
        });
        return services;
    }
}
