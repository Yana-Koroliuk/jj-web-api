using Azure.Monitor.OpenTelemetry.AspNetCore;
using JAM.Application.Abstractions.Quotas;
using JAM.API.Handlers;
using JAM.API.Routing;
using JAM.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenAI;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Stripe;

namespace JAM.API.Extensions;

internal static class ServiceCollectionExtensions
{
    internal static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCors(options =>
        {
            var allowedOrigins = configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];

            options.AddDefaultPolicy(builder =>
            {
                builder
                .WithOrigins(allowedOrigins)
                .AllowAnyMethod()
                .AllowAnyHeader();
            });
        });

        return services;
    }

    internal static IServiceCollection AddSwaggerGenWithAuth(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSwaggerGen(options =>
        {
            options.CustomSchemaIds(id => id.FullName!.Replace('+', '-'));

            options.AddSecurityDefinition("Keycloak", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Flows = new OpenApiOAuthFlows
                {
                    Implicit = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri($"{configuration.GetValue<string>("Authentication:Issuer")}/protocol/openid-connect/auth")
                    }
                }
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Id = "Keycloak",
                            Type = ReferenceType.SecurityScheme
                        },
                        In = ParameterLocation.Header,
                        Name ="Bearer",
                        Scheme="Bearer"
                    },
                    []
                }
            });
        });

        return services;
    }

    internal static IServiceCollection AddControllersWithKebabCaseRoutes(this IServiceCollection services)
    {
        services.AddControllers(options =>
        {
            options.Conventions.Add(new RouteTokenTransformerConvention(new SlugifyParameterTransformer()));
        });

        return services;
    }

    internal static IServiceCollection AddOpenTelemetryConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var otel = services.AddOpenTelemetry();

        otel.WithTracing(tracing =>
            {
                tracing.AddHttpClientInstrumentation()
                    .AddAspNetCoreInstrumentation();
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();
            });

        services.AddOpenTelemetryExporters(configuration);

        return services;
    }

    private static IServiceCollection AddOpenTelemetryExporters(this IServiceCollection services, IConfiguration configuration)
    {
        if (!string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            services.AddOpenTelemetry().UseOtlpExporter();
        }

        if (!string.IsNullOrEmpty(configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
        {
            services.AddOpenTelemetry().UseAzureMonitor();
        }

        return services;
    }

    internal static IServiceCollection AddDefaultHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddCheck(name: "self", tags: ["live"], check: () => HealthCheckResult.Healthy())
            .AddSqlServer(name: "sql-server", tags: ["db"], connectionString: configuration.GetConnectionString("DefaultConnection")!)
            .AddDbContextCheck<ApplicationDbContext>(name: "db-context", tags: ["db"]);

        return services;
    }

    internal static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var authenticationSettings = configuration.GetSection("Authentication");

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.MetadataAddress = authenticationSettings.GetValue<string>("MetadataAddress") ?? string.Empty;
            options.RequireHttpsMetadata = authenticationSettings.GetValue<bool>("RequireHttpsMetadata");

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidAudience = authenticationSettings.GetValue<string>("Audience"),
                ValidIssuer = authenticationSettings.GetValue<string>("Issuer"),
                ValidateAudience = authenticationSettings.GetValue<bool>("ValidateAudience"),
                ValidateIssuer = authenticationSettings.GetValue<bool>("ValidateIssuer"),
                ValidateLifetime = authenticationSettings.GetValue<bool>("ValidateLifetime"),
                RoleClaimType = authenticationSettings.GetValue<string>("RoleClaimType"),
            };
        });

        return services;
    }

    internal static IServiceCollection AddStripeConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var stripeSecretKey = configuration["Stripe:SecretKey"];

        StripeConfiguration.ApiKey = stripeSecretKey;

        services.AddHttpClient("Stripe");

        services.AddTransient<IStripeClient, StripeClient>(provider =>
        {
            var clientFactory = provider.GetRequiredService<IHttpClientFactory>();
            var httpClient = new SystemNetHttpClient(
                httpClient: clientFactory.CreateClient("Stripe"),
                maxNetworkRetries: StripeConfiguration.MaxNetworkRetries,
                enableTelemetry: StripeConfiguration.EnableTelemetry
            );

            return new StripeClient(apiKey: stripeSecretKey, httpClient: httpClient);
        });

        services.AddSingleton<CustomerService>();
        services.AddSingleton<SubscriptionService>();
        services.AddSingleton<PriceService>();

        return services;
    }

    internal static IServiceCollection AddOpenAiConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        var modelName = configuration["OpenAi:ModelName"];
        var apiKey = configuration["OpenAi:ApiKey"];

        services.AddChatClient(new OpenAIClient(apiKey).GetChatClient(modelName).AsIChatClient());

        return services;
    }

    internal static IServiceCollection AddQuotaConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<FreeTierQuotaOptions>, FreeTierQuotaOptionsValidator>();

        services.AddOptions<FreeTierQuotaOptions>()
            .Bind(configuration.GetSection(FreeTierQuotaOptions.SectionName))
            .ValidateOnStart();

        return services;
    }

    internal static IServiceCollection AddGlobalExceptionHandler(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }
}
