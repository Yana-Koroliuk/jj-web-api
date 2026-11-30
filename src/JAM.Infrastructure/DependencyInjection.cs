using JAM.Application.Abstractions.Ai;
using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Identity;
using JAM.Application.Abstractions.Security;
using JAM.Infrastructure.AI;
using JAM.Infrastructure.Data;
using JAM.Infrastructure.Identity.Keycloak;
using JAM.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace JAM.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<ConnectionStringsOptions>, ConnectionStringsOptionsValidator>();
        services.AddOptions<ConnectionStringsOptions>()
            .Bind(configuration.GetSection(ConnectionStringsOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<KeycloakOptions>, KeycloakOptionsValidator>();
        services.AddOptions<KeycloakOptions>()
            .Bind(configuration.GetSection(KeycloakOptions.SectionName))
            .ValidateOnStart();

        services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
        {
            var connectionStrings = serviceProvider.GetRequiredService<IOptions<ConnectionStringsOptions>>().Value;
            options.UseSqlServer(connectionStrings.DefaultConnection);
        });

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<IUserContext, UserContext>();

        services.AddHttpClient("keycloak-auth");
        services.AddHttpClient("keycloak-admin");
        services.AddHttpClient("openai-embeddings");
        services.AddHttpClient("azure-ai-search-rag");

        services.AddScoped<ITextEmbeddingService, OpenAiTextEmbeddingService>();
        services.AddScoped<IAiAnalysisRagSearchClient, AzureAiSearchRagSearchClient>();

        services.AddScoped<IKeycloakTokenService, KeycloakTokenService>();
        services.AddScoped<IIdentityProvider, KeycloakIdentityProvider>();

        return services;
    }
}
