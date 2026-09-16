using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Identity;
using JAM.Application.Abstractions.Security;
using JAM.Infrastructure.Data;
using JAM.Infrastructure.Identity.Keycloak;
using JAM.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JAM.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

        services.AddScoped<IUserContext, UserContext>();

        services.Configure<KeycloakOptions>(configuration.GetSection("Keycloak"));

        services.AddHttpClient("keycloak-auth");
        services.AddHttpClient("keycloak-admin");

        services.AddScoped<IKeycloakTokenService, KeycloakTokenService>();
        services.AddScoped<IIdentityProvider, KeycloakIdentityProvider>();

        return services;
    }
}
