using Azure.Monitor.OpenTelemetry.AspNetCore;
using JAM.API.Handlers;
using JAM.API.RateLimiting;
using JAM.API.Routing;
using JAM.Application.Abstractions.Configuration;
using JAM.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.RateLimiting;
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
using Stripe.Entitlements;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Security.Claims;

namespace JAM.API.Extensions;

internal static class ServiceCollectionExtensions
{
    internal static IServiceCollection AddRequiredConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<CorsSettingsOptions>, CorsSettingsOptionsValidator>();
        services.AddOptions<CorsSettingsOptions>()
            .Bind(configuration.GetSection(CorsSettingsOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<OpenAiOptions>, OpenAiOptionsValidator>();
        services.AddOptions<OpenAiOptions>()
            .Bind(configuration.GetSection(OpenAiOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<RagOptions>, RagOptionsValidator>();
        services.AddOptions<RagOptions>()
            .Bind(configuration.GetSection(RagOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<StripeOptions>, StripeOptionsValidator>();
        services.AddOptions<StripeOptions>()
            .Bind(configuration.GetSection(StripeOptions.SectionName))
            .ValidateOnStart();

        return services;
    }

    internal static IServiceCollection AddCorsPolicy(this IServiceCollection services)
    {
        services.AddSingleton<IConfigureOptions<CorsOptions>, ConfigureCorsPolicyOptions>();
        services.AddCors();
        return services;
    }

    internal static IServiceCollection AddSwaggerGenWithAuth(this IServiceCollection services)
    {
        services.AddSwaggerGen();
        services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerGenOptions>();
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

    internal static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((jwtBearerOptions, jwtOptionsAccessor) =>
            {
                var jwtOptions = jwtOptionsAccessor.Value;
                jwtBearerOptions.MetadataAddress = jwtOptions.MetadataAddress;
                jwtBearerOptions.RequireHttpsMetadata = jwtOptions.RequireHttpsMetadata;
                jwtBearerOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidAudience = jwtOptions.Audience,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = jwtOptions.ValidateAudience,
                    ValidateIssuer = jwtOptions.ValidateIssuer,
                    ValidateLifetime = jwtOptions.ValidateLifetime,
                    RoleClaimType = ClaimTypes.Role
                };
            });

        return services;
    }

    internal static IServiceCollection AddStripeConfiguration(this IServiceCollection services)
    {
        services.AddHttpClient("Stripe");

        services.AddTransient<IStripeClient, StripeClient>(provider =>
        {
            var stripeOptions = provider.GetRequiredService<IOptions<StripeOptions>>().Value;
            var clientFactory = provider.GetRequiredService<IHttpClientFactory>();
            var httpClient = new SystemNetHttpClient(
                httpClient: clientFactory.CreateClient("Stripe"),
                maxNetworkRetries: StripeConfiguration.MaxNetworkRetries,
                enableTelemetry: StripeConfiguration.EnableTelemetry
            );

            return new StripeClient(apiKey: stripeOptions.SecretKey, httpClient: httpClient);
        });

        services.AddScoped<CustomerService>(provider => new CustomerService(provider.GetRequiredService<IStripeClient>()));
        services.AddScoped<SubscriptionService>(provider => new SubscriptionService(provider.GetRequiredService<IStripeClient>()));
        services.AddScoped<PriceService>(provider => new PriceService(provider.GetRequiredService<IStripeClient>()));
        services.AddScoped<ActiveEntitlementService>(provider => new ActiveEntitlementService(provider.GetRequiredService<IStripeClient>()));

        return services;
    }

    internal static IServiceCollection AddOpenAiConfiguration(this IServiceCollection services)
    {
        services.AddSingleton<IChatClient>(provider =>
        {
            var openAiOptions = provider.GetRequiredService<IOptions<OpenAiOptions>>().Value;
            return new OpenAIClient(openAiOptions.ApiKey).GetChatClient(openAiOptions.ModelName).AsIChatClient();
        });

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

    internal static IServiceCollection AddRateLimitingConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<RateLimitingOptions>, RateLimitingOptionsValidator>();
        services.AddOptions<RateLimitingOptions>()
            .Bind(configuration.GetSection(RateLimitingOptions.SectionName))
            .ValidateOnStart();

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((options, rateLimitingOptionsAccessor) =>
            {
                var rateLimitingOptions = rateLimitingOptionsAccessor.Value;

                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = RateLimitRejectionHandler.HandleAsync;

                if (!rateLimitingOptions.Enabled)
                {
                    RateLimiterPolicyBuilder.ConfigureDisabled(options);
                    return;
                }

                RateLimiterPolicyBuilder.ConfigureEnabled(options, rateLimitingOptions);
            });

        return services;
    }

    internal static IServiceCollection AddGlobalExceptionHandler(this IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }

    private sealed class ConfigureCorsPolicyOptions(IOptions<CorsSettingsOptions> corsSettingsOptions) : IConfigureOptions<CorsOptions>
    {
        public void Configure(CorsOptions options)
        {
            var settings = corsSettingsOptions.Value;

            options.AddDefaultPolicy(builder =>
            {
                builder.WithOrigins(settings.AllowedOrigins)
                    .AllowAnyMethod()
                    .AllowAnyHeader();
            });
        }
    }

    private sealed class ConfigureSwaggerGenOptions(IOptions<JwtOptions> jwtOptions) : IConfigureOptions<SwaggerGenOptions>
    {
        public void Configure(SwaggerGenOptions options)
        {
            var jwt = jwtOptions.Value;

            options.CustomSchemaIds(id => id.FullName!.Replace('+', '-'));

            options.AddSecurityDefinition("Keycloak", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.OAuth2,
                Flows = new OpenApiOAuthFlows
                {
                    Implicit = new OpenApiOAuthFlow
                    {
                        AuthorizationUrl = new Uri($"{jwt.Issuer.TrimEnd('/')}/protocol/openid-connect/auth")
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
                        Name = "Bearer",
                        Scheme = "Bearer"
                    },
                    []
                }
            });
        }
    }
}
